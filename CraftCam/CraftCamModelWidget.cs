using System;
using Engine;
using Engine.Input;
using Game;

namespace CraftCam
{
	public class CraftCamModelWidget : ModelWidget
	{
		public Action<Vector2, bool> Dragged;
		public Action<float> Scrolled;
		public Vector2? m_lastDragPosition;

		public CraftCamModelWidget()
		{
			this.ClampToBounds = true;
			this.IsHitTestVisible = true;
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
	}
}
