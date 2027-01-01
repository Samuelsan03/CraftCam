using System;
using Engine;
using Engine.Graphics;
using Engine.Input;
using Engine.Media;
using Game;

namespace CraftCam
{
	// Widget de modelo propio, sin heredar del ModelWidget original:
	// un solo modelo, camara en perspectiva y dibujo con o sin skin.
	public class CraftCamModelWidget : Widget
	{
		public Action<Vector2, bool> Dragged;
		public Action<float> Scrolled;
		public Vector2? m_lastDragPosition;
		public Model Model;
		public Texture2D TextureOverride;
		public Vector2 Size { get; set; }
		public Vector3 ViewPosition;
		public Vector3 ViewTarget;
		public float ViewFov;
		public Matrix ModelMatrix = Matrix.Identity;
		public Matrix[] m_absoluteBoneTransforms;

		public static LitShader s_litShader = new LitShader(1, false, false, true, false, false, 1);
		public static ModelShader s_skinnedShader;
		public static Matrix[] s_jointMatrices;

		public CraftCamModelWidget()
		{
			this.Size = new Vector2(float.PositiveInfinity);
			this.ViewPosition = new Vector3(0f, 0f, -5f);
			this.ViewTarget = Vector3.Zero;
			this.ViewFov = 0.3f;
			this.ClampToBounds = true;
			this.IsHitTestVisible = true;
		}

		public void SetModel(string modelName, string textureOverrideName, Vector3 offset)
		{
			this.Model = ContentManager.Get<Model>(modelName);
			this.TextureOverride = string.IsNullOrEmpty(textureOverrideName) ? null : ContentManager.Get<Texture2D>(textureOverrideName);
			this.m_absoluteBoneTransforms = new Matrix[this.Model.Bones.Count];
			this.ModelMatrix = Matrix.Identity;
			Matrix[] absoluteTransforms = new Matrix[this.Model.Bones.Count];
			this.Model.CopyAbsoluteBoneTransformsTo(absoluteTransforms);
			BoundingBox boundingBox = this.Model.CalculateAbsoluteBoundingBox(absoluteTransforms);
			float size = MathUtils.Max(boundingBox.Size().X, 1.4f * boundingBox.Size().Y, boundingBox.Size().Z);
			this.ViewPosition = new Vector3(boundingBox.Center().X, 1.5f, boundingBox.Center().Z) + 2.6f * MathF.Pow(size, 0.75f) * offset;
			this.ViewTarget = boundingBox.Center();
			this.ViewFov = 0.3f;
		}

		public override void Update()
		{
			base.Update();
			if (base.Input.Drag != null && this.m_lastDragPosition == null && this.HitTest(base.Input.Drag.Value))
			{
				this.m_lastDragPosition = new Vector2?(this.ScreenToWidget(base.Input.Drag.Value));
			}
			if (this.m_lastDragPosition != null)
			{
				if (base.Input.Press != null)
				{
					Vector2 position = this.ScreenToWidget(base.Input.Press.Value);
					Vector2 delta = position - this.m_lastDragPosition.Value;
					if ((delta.X != 0f || delta.Y != 0f) && this.Dragged != null)
					{
						this.Dragged(delta, Keyboard.IsKeyDown(Key.Control));
					}
					this.m_lastDragPosition = new Vector2?(position);
				}
				else
				{
					this.m_lastDragPosition = null;
				}
			}
			if (base.Input.Scroll != null && this.HitTest(base.Input.Scroll.Value.XY) && this.Scrolled != null)
			{
				this.Scrolled(base.Input.Scroll.Value.Z);
			}
			if (this.m_lastDragPosition != null && (base.Input.Drag != null || base.Input.Hold != null))
			{
				base.Input.Clear();
			}
		}

		public override void MeasureOverride(Vector2 parentAvailableSize)
		{
			base.IsDrawRequired = (this.Model != null);
			base.DesiredSize = this.Size;
		}

		public override void Draw(Widget.DrawContext dc)
		{
			if (this.Model == null)
			{
				return;
			}
			Matrix viewMatrix = Matrix.CreateLookAt(this.ViewPosition, this.ViewTarget, Vector3.UnitY);
			Viewport viewport = Display.Viewport;
			float aspect = base.ActualSize.X / base.ActualSize.Y;
			Matrix projectionMatrix = Matrix.CreatePerspectiveFieldOfView(this.ViewFov, aspect, 0.1f, 100f) * MatrixUtils.CreateScaleTranslation(0.5f * base.ActualSize.X, -0.5f * base.ActualSize.Y, base.ActualSize.X / 2f, base.ActualSize.Y / 2f) * base.GlobalTransform * MatrixUtils.CreateScaleTranslation(2f / (float)viewport.Width, -2f / (float)viewport.Height, -1f, 1f);
			Display.DepthStencilState = DepthStencilState.Default;
			Display.BlendState = BlendState.AlphaBlend;
			Display.RasterizerState = RasterizerState.CullNoneScissor;
			this.ProcessBoneHierarchy(this.Model.RootBone, Matrix.Identity);
			if (this.Model.HasSkin)
			{
				this.DrawSkinnedModel(viewMatrix, projectionMatrix);
			}
			else
			{
				this.DrawModel(viewMatrix, projectionMatrix);
			}
		}

		public void DrawModel(Matrix viewMatrix, Matrix projectionMatrix)
		{
			LitShader shader = CraftCamModelWidget.s_litShader;
			shader.Transforms.View = viewMatrix;
			shader.Transforms.Projection = projectionMatrix;
			shader.SamplerState = SamplerState.PointClamp;
			shader.MaterialColor = new Vector4(Color.White * base.GlobalColorTransform);
			shader.AmbientLightColor = new Vector3(0.66f, 0.66f, 0.66f);
			shader.DiffuseLightColor1 = new Vector3(1f, 1f, 1f);
			shader.LightDirection1 = Vector3.Normalize(new Vector3(1f, 1f, 1f));
			shader.InstancesCount = 1;
			foreach (ModelMesh mesh in this.Model.Meshes)
			{
				shader.Transforms.World[0] = this.m_absoluteBoneTransforms[mesh.ParentBone.Index] * this.ModelMatrix;
				foreach (ModelMeshPart meshPart in mesh.MeshParts)
				{
					if (meshPart.IndicesCount != 0)
					{
						shader.Texture = this.GetTexture(meshPart);
						Display.DrawIndexed(PrimitiveType.TriangleList, shader, meshPart.VertexBuffer, meshPart.IndexBuffer, meshPart.StartIndex, meshPart.IndicesCount);
					}
				}
			}
		}

		public void DrawSkinnedModel(Matrix viewMatrix, Matrix projectionMatrix)
		{
			if (this.Model.Skin == null)
			{
				return;
			}
			if (CraftCamModelWidget.s_skinnedShader == null)
			{
				string vertexShader = ShaderCodeManager.GetFast("Shaders/Model.vsh");
				string pixelShader = ShaderCodeManager.GetFast("Shaders/Model.psh");
				if (string.IsNullOrEmpty(vertexShader) || string.IsNullOrEmpty(pixelShader))
				{
					return;
				}
				CraftCamModelWidget.s_skinnedShader = new ModelShader(vertexShader, pixelShader, false, 7, SubsystemModelsRenderer.MaxJointsCount);
			}
			ModelShader shader = CraftCamModelWidget.s_skinnedShader;
			Display.DepthStencilState = DepthStencilState.Default;
			if (CraftCamModelWidget.s_jointMatrices == null || CraftCamModelWidget.s_jointMatrices.Length < SubsystemModelsRenderer.MaxJointsCount)
			{
				CraftCamModelWidget.s_jointMatrices = new Matrix[SubsystemModelsRenderer.MaxJointsCount];
			}
			for (int i = this.CalculateJointMatrices(CraftCamModelWidget.s_jointMatrices); i < CraftCamModelWidget.s_jointMatrices.Length; i++)
			{
				CraftCamModelWidget.s_jointMatrices[i] = Matrix.Identity;
			}
			shader.JointMatrices = CraftCamModelWidget.s_jointMatrices;
			shader.Transforms.View = viewMatrix;
			shader.Transforms.Projection = projectionMatrix;
			shader.Transforms.World[0] = Matrix.Identity;
			shader.InstancesCount = 1;
			shader.MaterialColor = new Vector4(Color.White * base.GlobalColorTransform);
			shader.EmissionColor = Vector4.Zero;
			shader.AmbientLightColor = new Vector3(0.66f, 0.66f, 0.66f);
			shader.DiffuseLightColor1 = new Vector3(1f, 1f, 1f);
			shader.DiffuseLightColor2 = new Vector3(0.4f, 0.4f, 0.4f);
			shader.LightDirection1 = Vector3.Normalize(new Vector3(1f, 1f, 1f));
			shader.LightDirection2 = Vector3.Normalize(new Vector3(-1f, -0.5f, -0.25f));
			shader.FogColor = Vector3.Zero;
			shader.FogBottomTopDensity = new Vector3(0f, 1f, 0f);
			shader.HazeStartDensity = Vector2.Zero;
			shader.FogYMultiplier = 1f;
			shader.WorldUp = Vector3.UnitY;
			foreach (ModelMesh mesh in this.Model.Meshes)
			{
				foreach (ModelMeshPart meshPart in mesh.MeshParts)
				{
					if (meshPart.IndicesCount != 0)
					{
						shader.Texture = this.GetTexture(meshPart);
						shader.SamplerState = (this.Model.GetDefaultSamplerState() ?? SamplerState.LinearWrap);
						Display.DrawIndexed(PrimitiveType.TriangleList, shader, meshPart.VertexBuffer, meshPart.IndexBuffer, meshPart.StartIndex, meshPart.IndicesCount);
					}
				}
			}
		}

		public int CalculateJointMatrices(Matrix[] destination)
		{
			ModelSkin skin = this.Model.Skin;
			int count = Math.Min(skin.JointCount, destination.Length);
			Matrix rootTransform = this.Model.RootBone.Transform;
			Matrix inverseRootTransform = Matrix.Invert(rootTransform);
			for (int i = 0; i < count; i++)
			{
				if (i < skin.Joints.Count && skin.Joints[i] != null)
				{
					ModelBone bone = skin.Joints[i];
					Matrix inverseBindMatrix = (skin.InverseBindMatrices != null && i < skin.InverseBindMatrices.Length) ? skin.InverseBindMatrices[i] : Matrix.Identity;
					destination[i] = inverseBindMatrix * (this.m_absoluteBoneTransforms[bone.Index] * inverseRootTransform) * rootTransform * this.ModelMatrix;
				}
				else
				{
					destination[i] = Matrix.Identity;
				}
			}
			return count;
		}

		public void ProcessBoneHierarchy(ModelBone bone, Matrix currentTransform)
		{
			Matrix transform = bone.Transform;
			Matrix.MultiplyRestricted(ref transform, ref currentTransform, out this.m_absoluteBoneTransforms[bone.Index]);
			foreach (ModelBone childBone in bone.ChildBones)
			{
				this.ProcessBoneHierarchy(childBone, this.m_absoluteBoneTransforms[bone.Index]);
			}
		}

		public Texture2D GetTexture(ModelMeshPart meshPart)
		{
			if (this.TextureOverride != null)
			{
				return this.TextureOverride;
			}
			if (meshPart.MaterialIndex >= 0)
			{
				ModelMaterial material = this.Model.GetMaterial(meshPart.MaterialIndex);
				if (material != null && material.BaseColorTexture != null && material.BaseColorTexture.TextureIndex >= 0)
				{
					Texture2D texture = this.Model.GetTexture(material.BaseColorTexture.TextureIndex);
					if (texture != null)
					{
						return texture;
					}
				}
			}
			return Model.DefaultTransparentTexture;
		}
	}
}
