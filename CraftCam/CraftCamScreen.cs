using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Engine;
using Engine.Graphics;
using Engine.Media;
using Game;
using System.Globalization;
using System.Linq;
using System.Text;
using TemplatesDatabase;

namespace CraftCam
{
	public class CraftCamScreen : Screen
	{
		public enum CraftCamMode
		{
			Blocks,
			Creatures
		}

		public enum CraftCamBackground
		{
			Transparent,
			Black
		}

		public enum ModelView
		{
			Front,
			FrontRight,
			Right,
			BackRight,
			Back,
			BackLeft,
			Left,
			FrontLeft
		}

		public TextBoxWidget m_searchBox;
		public ListPanelWidget m_categoriesList;
		public LabelWidget m_blocksCountLabel;
		public BevelledRectangleWidget m_previewBackground;
		public List<string> m_categories = new List<string>();
		public int m_categoryIndex;
		public ListPanelWidget m_blocksList;
		public BlockIconWidget m_previewIcon;
		public LabelWidget m_blockNameLabel;
		public ButtonWidget m_sizeButton;
		public ButtonWidget m_backgroundButton;
		public ButtonWidget m_hiddenButton;
		public bool m_showHiddenBlocks;
		public ButtonWidget m_exportButton;
		public ButtonWidget m_exportAllButton;
		public LabelWidget m_modeTitleLabel;
		public CanvasWidget m_categoriesPanel;
		public ListPanelWidget m_creaturesList;
		public CraftCamModelWidget m_previewModel;
		public StackPanelWidget m_modelPanel;
		public ButtonWidget m_viewButton;
		public ButtonWidget m_centerButton;
		public ButtonWidget m_rotateLeftButton;
		public ButtonWidget m_rotateRightButton;
		public ButtonWidget m_rotateModeButton;
		public ButtonWidget m_moveModeButton;
		public bool m_moveMode;
		public ButtonWidget m_scaleDownButton;
		public ButtonWidget m_scaleUpButton;
		public List<BestiaryCreatureInfo> m_creatures = new List<BestiaryCreatureInfo>();
		public BestiaryCreatureInfo m_selectedCreature;
		public Screen m_previousScreen;
		public int m_selectedValue;
		public int[] m_exportSizes = new int[] { 128, 256, 512, 1024, 2048, 4096, 8192 };
		public int m_exportSizeIndex = 2;
		public CraftCamBackground[] m_backgrounds = new CraftCamBackground[] { CraftCamBackground.Transparent, CraftCamBackground.Black };
		public ModelView[] m_modelViews = new ModelView[]
		{
			ModelView.Front,
			ModelView.FrontRight,
			ModelView.Right,
			ModelView.BackRight,
			ModelView.Back,
			ModelView.BackLeft,
			ModelView.Left,
			ModelView.FrontLeft
		};
		public float[] m_modelViewAngles = new float[] { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
		public CraftCamMode m_mode;
		public CraftCamBackground m_background;
		public ModelView m_modelView;
		public float m_modelYaw;
		public float m_modelPitch;
		public Vector2 m_modelOffset;
		public float m_modelScale = 1f;
		public bool m_modelAtPreset = true;

		public static readonly string ExportDir = ModsManager.ExternalPath + "/CraftCam/BlockIcons";
		public static readonly string CreaturesExportDir = ModsManager.ExternalPath + "/CraftCam/Creatures";

		public CraftCamScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/CraftCamScreen");
			this.LoadContents(this, node);
			this.m_blocksList = this.Children.Find<ListPanelWidget>("BlocksList", true);
			this.m_previewIcon = this.Children.Find<BlockIconWidget>("PreviewIcon", true);
			this.m_blockNameLabel = this.Children.Find<LabelWidget>("BlockName", true);
			this.m_sizeButton = this.Children.Find<ButtonWidget>("SizeButton", true);
			this.m_backgroundButton = this.Children.Find<ButtonWidget>("BackgroundButton", true);
			this.m_hiddenButton = this.Children.Find<ButtonWidget>("HiddenButton", true);
			this.m_exportButton = this.Children.Find<ButtonWidget>("ExportButton", true);
			this.m_exportAllButton = this.Children.Find<ButtonWidget>("ExportAllButton", true);
			this.m_searchBox = this.Children.Find<TextBoxWidget>("SearchBox", true);
			this.m_categoriesList = this.Children.Find<ListPanelWidget>("CategoriesList", true);
			this.m_blocksCountLabel = this.Children.Find<LabelWidget>("BlocksCount", true);
			this.m_previewBackground = this.Children.Find<BevelledRectangleWidget>("PreviewBackground", true);
			this.m_modeTitleLabel = this.Children.Find<LabelWidget>("ModeTitle", true);
			this.m_categoriesPanel = this.Children.Find<CanvasWidget>("CategoriesPanel", true);
			this.m_creaturesList = this.Children.Find<ListPanelWidget>("CreaturesList", true);
			this.m_previewModel = this.Children.Find<CraftCamModelWidget>("PreviewModel", true);
			this.m_modelPanel = this.Children.Find<StackPanelWidget>("ModelPanel", true);
			this.m_viewButton = this.Children.Find<ButtonWidget>("ViewButton", true);
			this.m_centerButton = this.Children.Find<ButtonWidget>("CenterButton", true);
			this.m_rotateLeftButton = this.Children.Find<ButtonWidget>("RotateLeftButton", true);
			this.m_rotateRightButton = this.Children.Find<ButtonWidget>("RotateRightButton", true);
			this.m_rotateModeButton = this.Children.Find<ButtonWidget>("RotateModeButton", true);
			this.m_moveModeButton = this.Children.Find<ButtonWidget>("MoveModeButton", true);
			this.m_scaleDownButton = this.Children.Find<ButtonWidget>("ScaleDownButton", true);
			this.m_scaleUpButton = this.Children.Find<ButtonWidget>("ScaleUpButton", true);
			this.m_previewModel.Dragged = delegate (Vector2 delta, bool pan)
			{
				if (pan || this.m_moveMode)
				{
					float size = Math.Max(1f, this.m_previewModel.ActualSize.X);
					this.m_modelOffset.X = Math.Max(-0.5f, Math.Min(0.5f, this.m_modelOffset.X + delta.X / size * 0.35f));
					this.m_modelOffset.Y = Math.Max(-0.5f, Math.Min(0.5f, this.m_modelOffset.Y - delta.Y / size * 0.35f));
				}
				else
				{
					this.m_modelYaw = (this.m_modelYaw + delta.X * 0.5f + 360f) % 360f;
					this.m_modelPitch = Math.Max(-85f, Math.Min(85f, this.m_modelPitch - delta.Y * 0.5f));
					this.m_modelAtPreset = false;
				}
				this.UpdateModelPreview();
			};
			this.m_previewModel.Scrolled = delegate (float scroll)
			{
				this.m_modelScale = Math.Max(0.4f, Math.Min(3f, this.m_modelScale * (float)Math.Pow(1.15, scroll)));
				this.UpdateModelPreview();
			};

			this.m_categories.Add(null);
			this.m_categories.AddRange(BlocksManager.Categories);

			this.m_categoriesList.ItemWidgetFactory = delegate (object item)
			{
				LabelWidget labelWidget = new LabelWidget();
				labelWidget.Text = this.GetCategoryText((string)item);
				labelWidget.Margin = new Vector2(15f, 0f);
				labelWidget.VerticalAlignment = WidgetAlignment.Center;
				labelWidget.FontScale = 0.9f;
				return labelWidget;
			};

			this.m_categoriesList.ItemClicked = delegate (object item)
			{
				string category = (string)item;
				this.m_categoryIndex = this.m_categories.IndexOf((category.Length == 0) ? null : category);
				this.PopulateBlocksList();
			};

			foreach (string category in this.m_categories)
			{
				this.m_categoriesList.AddItem(category ?? string.Empty);
			}
			this.m_searchBox.TextChanged += delegate (TextBoxWidget textBox)
			{
				if (this.m_mode == CraftCamMode.Blocks)
				{
					this.PopulateBlocksList();
				}
				else
				{
					this.PopulateCreaturesList();
				}
			};
			this.m_blocksList.ItemWidgetFactory = delegate (object item)
			{
				int value = (int)item;
				Block block = BlocksManager.Blocks[Terrain.ExtractContents(value)];
				StackPanelWidget itemWidget = new StackPanelWidget();
				itemWidget.Direction = LayoutDirection.Horizontal;
				BlockIconWidget iconWidget = new BlockIconWidget();
				iconWidget.Size = new Vector2(56f, 56f);
				iconWidget.Value = value;
				iconWidget.VerticalAlignment = WidgetAlignment.Center;
				itemWidget.Children.Add(iconWidget);
				CanvasWidget spacerWidget = new CanvasWidget();
				spacerWidget.Size = new Vector2(10f, 0f);
				itemWidget.Children.Add(spacerWidget);
				LabelWidget labelWidget = new LabelWidget();
				labelWidget.Text = block.GetDisplayName(null, value);
				labelWidget.VerticalAlignment = WidgetAlignment.Center;
				itemWidget.Children.Add(labelWidget);
				return itemWidget;
			};
			this.m_blocksList.ItemClicked = delegate (object item)
			{
				this.SelectBlock((int)item);
			};
			this.m_creaturesList.ItemWidgetFactory = delegate (object item)
			{
				BestiaryCreatureInfo info = (BestiaryCreatureInfo)item;
				StackPanelWidget itemWidget = new StackPanelWidget();
				itemWidget.Direction = LayoutDirection.Horizontal;
				CraftCamModelWidget modelWidget = new CraftCamModelWidget();
				modelWidget.Size = new Vector2(56f, 56f);
				modelWidget.VerticalAlignment = WidgetAlignment.Center;
				modelWidget.IsHitTestVisible = false;
				modelWidget.SetModel(info.ModelName, info.TextureOverride, new Vector3(-1f, 0f, -1f));
				itemWidget.Children.Add(modelWidget);
				CanvasWidget spacerWidget = new CanvasWidget();
				spacerWidget.Size = new Vector2(10f, 0f);
				itemWidget.Children.Add(spacerWidget);
				LabelWidget labelWidget = new LabelWidget();
				labelWidget.Text = info.DisplayName;
				labelWidget.VerticalAlignment = WidgetAlignment.Center;
				itemWidget.Children.Add(labelWidget);
				return itemWidget;
			};
			this.m_creaturesList.ItemClicked = delegate (object item)
			{
				this.SelectCreature((BestiaryCreatureInfo)item);
			};
			this.UpdateExportButtonsText();
			this.UpdateViewButtonText();
		}

		public override void Enter(object[] parameters)
		{
			this.m_previousScreen = ScreensManager.PreviousScreen;
			if (parameters.Length > 0 && parameters[0] is CraftCamMode)
			{
				this.SetMode((CraftCamMode)parameters[0]);
			}
			else if (this.m_blocksList.Items.Count == 0)
			{
				this.PopulateBlocksList();
			}
		}

		public override void Update()
		{
			if (this.m_sizeButton.IsClicked)
			{
				this.m_exportSizeIndex = (this.m_exportSizeIndex + 1) % this.m_exportSizes.Length;
				this.UpdateExportButtonsText();
			}

			if (this.m_backgroundButton.IsClicked)
			{
				this.m_background = this.m_backgrounds[((int)this.m_background + 1) % this.m_backgrounds.Length];
				this.UpdateExportButtonsText();
			}

			if (this.m_hiddenButton.IsClicked)
			{
				this.m_showHiddenBlocks = !this.m_showHiddenBlocks;
				this.UpdateExportButtonsText();
				this.PopulateBlocksList();
			}

			if (this.m_mode == CraftCamMode.Creatures)
			{
				if (this.m_viewButton.IsClicked)
				{
					int index = ((int)this.m_modelView + 1) % this.m_modelViews.Length;
					this.SetModelView(this.m_modelViews[index]);
				}

				if (this.m_centerButton.IsClicked)
				{
					this.m_modelOffset = Vector2.Zero;
					this.m_modelScale = 1f;
					this.SetModelView(ModelView.Front);
				}

				if (this.m_rotateLeftButton.IsClicked)
				{
					this.m_modelYaw = (this.m_modelYaw + 345f) % 360f;
					this.m_modelAtPreset = false;
					this.UpdateModelPreview();
				}

				if (this.m_rotateRightButton.IsClicked)
				{
					this.m_modelYaw = (this.m_modelYaw + 15f) % 360f;
					this.m_modelAtPreset = false;
					this.UpdateModelPreview();
				}

				if (this.m_rotateModeButton.IsClicked)
				{
					this.m_moveMode = false;
					this.UpdateDragModeButtons();
				}

				if (this.m_moveModeButton.IsClicked)
				{
					this.m_moveMode = true;
					this.UpdateDragModeButtons();
				}

				if (this.m_scaleDownButton.IsClicked)
				{
					this.m_modelScale = Math.Max(0.4f, this.m_modelScale / 1.15f);
					this.UpdateModelPreview();
				}

				if (this.m_scaleUpButton.IsClicked)
				{
					this.m_modelScale = Math.Min(3f, this.m_modelScale * 1.15f);
					this.UpdateModelPreview();
				}
			}

			// Exportar bloque seleccionado.
			if (this.m_exportButton.IsClicked)
			{
				try
				{
					string path = (this.m_mode == CraftCamMode.Blocks) ? this.ExportBlockIcon(this.m_selectedValue) : this.ExportCreature(this.m_selectedCreature);

					DialogsManager.ShowDialog(null, new MessageDialog(
						"CraftCam",
						string.Format(LanguageControl.Get("CraftCamScreen", 6), path),
						LanguageControl.Ok,
						null,
						null
					));
				}
				catch (Exception ex)
				{
					DialogsManager.ShowDialog(null, new MessageDialog(
						"CraftCam",
						ex.Message,
						LanguageControl.Ok,
						null,
						null
					));
				}
			}

			// Exportar todos los bloques.
			if (this.m_exportAllButton.IsClicked)
			{
				try
				{
					int count = (this.m_mode == CraftCamMode.Blocks) ? this.ExportAllBlockIcons() : this.ExportAllCreatures();

					DialogsManager.ShowDialog(null, new MessageDialog(
						"CraftCam",
						string.Format(LanguageControl.Get("CraftCamScreen", (this.m_mode == CraftCamMode.Blocks) ? 7 : 10), count, (this.m_mode == CraftCamMode.Blocks) ? ExportDir : CreaturesExportDir),
						LanguageControl.Ok,
						null,
						null
					));
				}
				catch (Exception ex)
				{
					DialogsManager.ShowDialog(null, new MessageDialog(
						"CraftCam",
						ex.Message,
						LanguageControl.Ok,
						null,
						null
					));
				}
			}

			if (base.Input.Back || base.Input.Cancel || this.Children.Find<ButtonWidget>("TopBar.Back", true).IsClicked)
			{
				ScreensManager.SwitchScreen(this.m_previousScreen, Array.Empty<object>());
			}
		}

		public void PopulateBlocksList()
		{
			this.m_blocksList.ClearItems();

			string category = this.m_categories[this.m_categoryIndex];
			string search = this.NormalizeText(this.m_searchBox.Text);

			List<KeyValuePair<int, int>> list = new List<KeyValuePair<int, int>>();

			foreach (Block block in BlocksManager.Blocks)
			{
				if (block == null)
				{
					continue;
				}

				List<int> values = new List<int>(block.GetCreativeValues());
				// Los escondidos no tienen valor creativo: entran solo si la configuracion esta activa.
				if (values.Count == 0)
				{
					if (!this.m_showHiddenBlocks)
					{
						continue;
					}
					values.Add(Terrain.MakeBlockValue(block.BlockIndex, 0, 0));
				}
				foreach (int value in values)
				{
					if (category != null && block.GetCategory(value) != category)
					{
						continue;
					}

					if (search.Length > 0 && !this.MatchesSearch(block, value, search))
					{
						continue;
					}

					list.Add(new KeyValuePair<int, int>(
						block.GetDisplayOrder(value),
						value
					));
				}
			}

			list.Sort(delegate (KeyValuePair<int, int> a, KeyValuePair<int, int> b)
			{
				return a.Key.CompareTo(b.Key);
			});

			foreach (KeyValuePair<int, int> pair in list)
			{
				this.m_blocksList.AddItem(pair.Value);
			}

			// Actualizar contador de bloques.
			this.m_blocksCountLabel.Text = string.Format(LanguageControl.Get("CraftCamScreen", 1), list.Count);

			if (list.Count > 0)
			{
				this.SelectBlock(list[0].Value);
			}
			else
			{
				this.m_blockNameLabel.Text = LanguageControl.Get("CraftCamScreen", 2);
			}
		}

		public void SetMode(CraftCamMode mode)
		{
			this.m_mode = mode;
			this.Children.Find<LabelWidget>("TopBar.Label", true).Text = LanguageControl.GetContentWidgets("CraftCamScreen", (mode == CraftCamMode.Blocks) ? 2 : 3);
			this.m_modeTitleLabel.Text = (mode == CraftCamMode.Blocks) ? LanguageControl.GetContentWidgets("CraftCamScreen", 4) : LanguageControl.Get(new string[] { "ContentWidgets", "CraftCamScreen", "10", ((int)mode).ToString() });
			this.m_categoriesPanel.IsVisible = (mode == CraftCamMode.Blocks);
			this.m_blocksList.IsVisible = (mode == CraftCamMode.Blocks);
			this.m_creaturesList.IsVisible = (mode == CraftCamMode.Creatures);
			this.m_previewIcon.IsVisible = (mode == CraftCamMode.Blocks);
			this.m_previewModel.IsVisible = (mode == CraftCamMode.Creatures);
			this.m_modelPanel.IsVisible = (mode == CraftCamMode.Creatures);
			this.m_hiddenButton.IsVisible = (mode == CraftCamMode.Blocks);
			if (mode == CraftCamMode.Blocks)
			{
				this.PopulateBlocksList();
			}
			else
			{
				this.PopulateCreaturesList();
			}
		}

		public void PopulateCreaturesList()
		{
			if (this.m_creatures.Count == 0)
			{
				foreach (ValuesDictionary valuesDictionary in DatabaseManager.EntitiesValuesDictionaries)
				{
					ValuesDictionary creatureValues = DatabaseManager.FindValuesDictionaryForComponent(valuesDictionary, typeof(ComponentCreature));
					if (creatureValues == null)
					{
						continue;
					}
					string displayName = creatureValues.GetValue<string>("DisplayName") ?? string.Empty;
					if (displayName.StartsWith('[') && displayName.EndsWith(']'))
					{
						string[] array = displayName.Substring(1, displayName.Length - 2).Split(':', StringSplitOptions.RemoveEmptyEntries);
						displayName = (array.Length > 1) ? LanguageControl.GetDatabase("DisplayName", array[1]) : string.Empty;
					}
					// Sin DisplayName es plantilla base, como la raya: no cuenta.
					if (string.IsNullOrEmpty(displayName))
					{
						continue;
					}
					// Incluye los personajes ocultos (sin huevo o EggTypeIndex negativo), al final.
					int order = int.MaxValue;
					ValuesDictionary eggValues = valuesDictionary.GetValue<ValuesDictionary>("CreatureEggData", null);
					ValuesDictionary playerValues = valuesDictionary.GetValue<ValuesDictionary>("Player", null);
					if (playerValues != null)
					{
						order = -1;
					}
					else if (eggValues != null)
					{
						int eggTypeIndex = eggValues.GetValue<int>("EggTypeIndex");
						if (eggTypeIndex >= 0)
						{
							order = eggTypeIndex;
						}
					}
					ValuesDictionary modelValues = DatabaseManager.FindValuesDictionaryForComponent(valuesDictionary, typeof(ComponentCreatureModel));
					string modelName = (modelValues != null) ? modelValues.GetValue<string>("ModelName") : null;
					// Se excluyen las descartadas sin modelo, como la alpaca.
					if (string.IsNullOrEmpty(modelName) || ContentManager.Get<Model>(modelName, null, false) == null)
					{
						continue;
					}
					this.m_creatures.Add(new BestiaryCreatureInfo
					{
						EntityValuesDictionary = valuesDictionary,
						Order = order,
						DisplayName = displayName,
						ModelName = modelName,
						TextureOverride = modelValues.GetValue<string>("TextureOverride")
					});
				}
				this.m_creatures = this.m_creatures.OrderBy(delegate (BestiaryCreatureInfo info)
				{
					return info.Order;
				}).ToList();
			}

			this.m_creaturesList.ClearItems();
			string search = this.NormalizeText(this.m_searchBox.Text);
			foreach (BestiaryCreatureInfo info in this.m_creatures)
			{
				if (search.Length > 0
					&& !this.NormalizeText(info.DisplayName).Contains(search)
					&& !this.NormalizeText(info.EntityValuesDictionary.DatabaseObject.Name).Contains(search))
				{
					continue;
				}
				this.m_creaturesList.AddItem(info);
			}

			this.m_blocksCountLabel.Text = string.Format(LanguageControl.Get("CraftCamScreen", 8), this.m_creaturesList.Items.Count);

			if (this.m_creaturesList.Items.Count > 0)
			{
				this.SelectCreature((BestiaryCreatureInfo)this.m_creaturesList.Items[0]);
			}
			else
			{
				this.m_selectedCreature = null;
				this.m_blockNameLabel.Text = LanguageControl.Get("CraftCamScreen", 9);
			}
		}

		public void SelectCreature(BestiaryCreatureInfo info)
		{
			this.m_selectedCreature = info;
			this.UpdateModelPreview();
			this.m_blockNameLabel.Text = info.DisplayName;
		}

		public void SetModelView(ModelView view)
		{
			this.m_modelView = view;
			this.m_modelYaw = this.m_modelViewAngles[(int)view];
			this.m_modelPitch = 0f;
			this.m_modelAtPreset = true;
			this.UpdateModelPreview();
		}

		public void UpdateModelPreview()
		{
			if (this.m_selectedCreature != null)
			{
				this.m_previewModel.SetModel(this.m_selectedCreature.ModelName, this.m_selectedCreature.TextureOverride, new Vector3(-1f, 0f, -1f));
				this.ApplyModelTransform(this.m_previewModel);
			}
			this.UpdateViewButtonText();
		}

		public void ApplyModelTransform(CraftCamModelWidget modelWidget)
		{
			Vector3 center = modelWidget.ViewTarget;
			float distance = (modelWidget.ViewPosition - center).Length();
			modelWidget.ViewPosition = center + Vector3.Normalize(new Vector3(0f, 0.08f, -1f)) * distance;
			modelWidget.ViewTarget = center;
			float yawRadians = (float)(this.m_modelYaw * Math.PI / 180.0);
			float pitchRadians = (float)(this.m_modelPitch * Math.PI / 180.0);
			modelWidget.ModelMatrix =
				Matrix.CreateTranslation(-center.X, -center.Y, -center.Z) *
				Matrix.CreateScale(this.m_modelScale, this.m_modelScale, this.m_modelScale) *
				Matrix.CreateFromAxisAngle(new Vector3(1f, 0f, 0f), pitchRadians) *
				Matrix.CreateRotationY(yawRadians) *
				Matrix.CreateTranslation(center + new Vector3(-this.m_modelOffset.X, this.m_modelOffset.Y, 0f) * distance);
		}

		public void UpdateViewButtonText()
		{
			string viewText;
			if (this.m_modelAtPreset)
			{
				viewText = LanguageControl.Get(new string[] { "CraftCamScreen", "11", ((int)this.m_modelView).ToString() });
			}
			else
			{
				viewText = string.Format(LanguageControl.Get("CraftCamScreen", 13), (int)this.m_modelYaw);
			}
			this.m_viewButton.Text = string.Format(LanguageControl.Get("CraftCamScreen", 12), viewText);
		}

		public string GetCategoryText(string category)
		{
			return LanguageControl.Get(new string[]
			{
		"BlocksManager",
		(category.Length == 0) ? "All Blocks" : category
			});
		}

		public bool MatchesSearch(Block block, int value, string search)
		{
			string[] names = new string[]
			{
		block.GetDisplayName(null, value),
		this.GetEnglishDisplayName(block, value),
		block.DefaultDisplayName,
		block.GetType().Name,
		block.GetCraftingId(value)
			};
			foreach (string name in names)
			{
				if (this.NormalizeText(name).Contains(search))
				{
					return true;
				}
			}
			return false;
		}

		public string GetEnglishDisplayName(Block block, int value)
		{
			bool flag;
			string result = LanguageControl.Get(out flag, LanguageControl.englishJsonNode, "Blocks", block.GetType().Name + ":" + Terrain.ExtractData(value), "DisplayName");
			if (!flag)
			{
				result = LanguageControl.Get(out flag, LanguageControl.englishJsonNode, "Blocks", block.GetType().Name + ":0", "DisplayName");
			}
			return flag ? result : string.Empty;
		}

		public string NormalizeText(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return string.Empty;
			}
			string normalized = text.Normalize(NormalizationForm.FormD);
			StringBuilder stringBuilder = new StringBuilder();
			foreach (char c in normalized)
			{
				if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
				{
					continue;
				}
				if (char.IsLetterOrDigit(c))
				{
					stringBuilder.Append(char.ToLowerInvariant(c));
				}
			}
			return stringBuilder.ToString();
		}

		public void SelectBlock(int value)
		{
			Block block = BlocksManager.Blocks[Terrain.ExtractContents(value)];
			this.m_selectedValue = value;
			this.m_previewIcon.Value = value;
			this.m_blockNameLabel.Text = block.GetDisplayName(null, value);
		}

		public void UpdateExportButtonsText()
		{
			int size = this.m_exportSizes[this.m_exportSizeIndex];

			this.m_sizeButton.Text = string.Format(LanguageControl.Get("CraftCamScreen", 3), size, size);

			this.m_backgroundButton.Text = string.Format(LanguageControl.Get("CraftCamScreen", 4),
	LanguageControl.Get(new string[] { "CraftCamScreen", "5", ((int)this.m_background).ToString() }));

			this.m_hiddenButton.Text = string.Format(LanguageControl.Get("CraftCamScreen", 14), this.m_showHiddenBlocks ? LanguageControl.On : LanguageControl.Off);

			// Actualizar fondo del visor.
			this.m_previewBackground.CenterColor =
				(this.m_background == CraftCamBackground.Black)
				? Color.Black
				: new Color(0, 0, 0, 140);
		}

		public Color GetBackgroundColor()
		{
			if (this.m_background == CraftCamBackground.Black)
			{
				return Color.Black;
			}
			return Color.Transparent;
		}

		public string ExportBlockIcon(int value)
		{
			int size = this.m_exportSizes[this.m_exportSizeIndex];
			using (RenderTarget2D renderTarget = new RenderTarget2D(size, size, 1, ColorFormat.Rgba8888, DepthFormat.Depth24Stencil8))
			{
				return this.ExportBlockIcon(value, renderTarget, true);
			}
		}

		public int ExportAllBlockIcons()
		{
			int size = this.m_exportSizes[this.m_exportSizeIndex];
			int count = 0;
			using (RenderTarget2D renderTarget = new RenderTarget2D(size, size, 1, ColorFormat.Rgba8888, DepthFormat.Depth24Stencil8))
			{
				foreach (object item in this.m_blocksList.Items)
				{
					this.ExportBlockIcon((int)item, renderTarget, false);
					count++;
				}
			}
			return count;
		}

		public string ExportBlockIcon(int value, RenderTarget2D renderTarget, bool overwrite)
		{
			int size = renderTarget.Width;
			BlockIconWidget iconWidget = new BlockIconWidget();
			iconWidget.Size = new Vector2(size, size);
			iconWidget.Value = value;
			Widget.LayoutWidgetsHierarchy(iconWidget, new Vector2(size, size));
			RenderTarget2D previousRenderTarget = Display.RenderTarget;
			try
			{
				Display.RenderTarget = renderTarget;
				Display.Clear(this.GetBackgroundColor(), 1f);
				Widget.DrawWidgetsHierarchy(iconWidget);
			}
			finally
			{
				Display.RenderTarget = previousRenderTarget;
			}
			if (!Storage.DirectoryExists(ModsManager.ExternalPath + "/CraftCam"))
			{
				Storage.CreateDirectory(ModsManager.ExternalPath + "/CraftCam");
			}
			if (!Storage.DirectoryExists(ExportDir))
			{
				Storage.CreateDirectory(ExportDir);
			}
			Block block = BlocksManager.Blocks[Terrain.ExtractContents(value)];
			string filename = block.GetDisplayName(null, value);
			foreach (char c in new char[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' })
			{
				filename = filename.Replace(c, '_');
			}
			filename = filename.Trim();
			if (filename.Length == 0)
			{
				filename = block.GetType().Name;
			}
			filename += (this.m_background == CraftCamBackground.Transparent) ? "_transparent" : "_black";
			string path = Storage.CombinePaths(new string[] { ExportDir, filename + ".png" });
			if (!overwrite)
			{
				int num = 2;
				while (Storage.FileExists(path))
				{
					path = Storage.CombinePaths(new string[] { ExportDir, filename + " (" + num + ").png" });
					num++;
				}
			}
			using (Stream stream = Storage.OpenFile(path, OpenFileMode.CreateOrOpen))
			{
				if (stream.CanSeek)
				{
					stream.SetLength(0L);
				}
				Image.Save(renderTarget.GetData(new Rectangle(0, 0, renderTarget.Width, renderTarget.Height)), stream, ImageFileFormat.Png, this.m_background == CraftCamBackground.Transparent, false);
			}
			return path;
		}

		public string ExportCreature(BestiaryCreatureInfo info)
		{
			int size = this.m_exportSizes[this.m_exportSizeIndex];
			using (RenderTarget2D renderTarget = new RenderTarget2D(size, size, 1, ColorFormat.Rgba8888, DepthFormat.Depth24Stencil8))
			{
				return this.ExportCreature(info, renderTarget, true);
			}
		}

		public int ExportAllCreatures()
		{
			int size = this.m_exportSizes[this.m_exportSizeIndex];
			int count = 0;
			using (RenderTarget2D renderTarget = new RenderTarget2D(size, size, 1, ColorFormat.Rgba8888, DepthFormat.Depth24Stencil8))
			{
				foreach (object item in this.m_creaturesList.Items)
				{
					this.ExportCreature((BestiaryCreatureInfo)item, renderTarget, false);
					count++;
				}
			}
			return count;
		}

		public string ExportCreature(BestiaryCreatureInfo info, RenderTarget2D renderTarget, bool overwrite)
		{
			int size = renderTarget.Width;
			CraftCamModelWidget modelWidget = new CraftCamModelWidget();
			modelWidget.Size = new Vector2(size, size);
			modelWidget.SetModel(info.ModelName, info.TextureOverride, new Vector3(-1f, 0f, -1f));
			this.ApplyModelTransform(modelWidget);
			Widget.LayoutWidgetsHierarchy(modelWidget, new Vector2(size, size));
			RenderTarget2D previousRenderTarget = Display.RenderTarget;
			try
			{
				Display.RenderTarget = renderTarget;
				Display.Clear(this.GetBackgroundColor(), 1f);
				Widget.DrawWidgetsHierarchy(modelWidget);
			}
			finally
			{
				Display.RenderTarget = previousRenderTarget;
			}
			if (!Storage.DirectoryExists(ModsManager.ExternalPath + "/CraftCam"))
			{
				Storage.CreateDirectory(ModsManager.ExternalPath + "/CraftCam");
			}
			if (!Storage.DirectoryExists(CreaturesExportDir))
			{
				Storage.CreateDirectory(CreaturesExportDir);
			}
			string filename = info.DisplayName;
			foreach (char c in new char[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' })
			{
				filename = filename.Replace(c, '_');
			}
			filename = filename.Trim();
			if (filename.Length == 0)
			{
				filename = info.EntityValuesDictionary.DatabaseObject.Name;
			}
			filename += "_" + (this.m_modelAtPreset ? this.m_modelView.ToString().ToLowerInvariant() : ((int)this.m_modelYaw) + "deg");
			filename += (this.m_background == CraftCamBackground.Transparent) ? "_transparent" : "_black";
			string path = Storage.CombinePaths(new string[] { CreaturesExportDir, filename + ".png" });
			if (!overwrite)
			{
				int num = 2;
				while (Storage.FileExists(path))
				{
					path = Storage.CombinePaths(new string[] { CreaturesExportDir, filename + " (" + num + ").png" });
					num++;
				}
			}
			using (Stream stream = Storage.OpenFile(path, OpenFileMode.CreateOrOpen))
			{
				if (stream.CanSeek)
				{
					stream.SetLength(0L);
				}
				Image.Save(renderTarget.GetData(new Rectangle(0, 0, renderTarget.Width, renderTarget.Height)), stream, ImageFileFormat.Png, this.m_background == CraftCamBackground.Transparent, false);
			}
			return path;
		}

		public void UpdateDragModeButtons()
		{
			BevelledButtonWidget rotateButton = (BevelledButtonWidget)this.m_rotateModeButton;
			BevelledButtonWidget moveButton = (BevelledButtonWidget)this.m_moveModeButton;
			rotateButton.CenterColor = this.m_moveMode ? new Color(62, 60, 66) : new Color(176, 116, 32);
			rotateButton.BevelColor = this.m_moveMode ? new Color(130, 118, 100) : new Color(255, 190, 80);
			moveButton.CenterColor = this.m_moveMode ? new Color(176, 116, 32) : new Color(62, 60, 66);
			moveButton.BevelColor = this.m_moveMode ? new Color(255, 190, 80) : new Color(130, 118, 100);
		}
	}
}
