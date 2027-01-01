using System;
using Engine;
using Game;

namespace CraftCam
{
	public class CraftCamModLoader : ModLoader
	{
		public MainMenuScreen m_mainMenuScreen;
		public BevelledButtonWidget m_button;

		public override void __ModInitialize()
		{
			ModsManager.RegisterHook("OnMainMenuScreenCreated", this);
			ModsManager.RegisterHook("AfterWidgetUpdate", this);
		}

		public override void OnMainMenuScreenCreated(MainMenuScreen mainMenuScreen, StackPanelWidget leftBottomBar, StackPanelWidget rightBottomBar)
		{
			this.m_mainMenuScreen = mainMenuScreen;
			if (rightBottomBar != null)
			{
				this.m_button = rightBottomBar.Children.Find<BevelledButtonWidget>("CraftCamButton", false);
				if (this.m_button == null)
				{
					this.m_button = CreateCraftCamButton();
					rightBottomBar.Children.Add(this.m_button);
				}
			}
		}

		public override void AfterWidgetUpdate(Widget widget)
		{
			if (widget == this.m_mainMenuScreen && this.m_button != null && this.m_button.IsClicked)
			{
				if (!ScreensManager.m_screens.ContainsKey("CraftCamMenu"))
				{
					ScreensManager.m_screens["CraftCamMenu"] = new CraftCamMenuScreen();
				}
				ScreensManager.SwitchScreen("CraftCamMenu", Array.Empty<object>());
			}
		}

		public static BevelledButtonWidget CreateCraftCamButton()
		{
			BevelledButtonWidget button = new BevelledButtonWidget();
			button.Name = "CraftCamButton";
			button.Size = new Vector2(60f, 60f);
			Game.RectangleWidget iconWidget = new Game.RectangleWidget();
			iconWidget.Size = new Vector2(28f, 28f);
			iconWidget.HorizontalAlignment = WidgetAlignment.Center;
			iconWidget.VerticalAlignment = WidgetAlignment.Center;
			iconWidget.Subtexture = ContentManager.Get<Subtexture>("Textures/Gui/camera icon");
			iconWidget.OutlineColor = Color.Transparent;
			iconWidget.FillColor = Color.White;
			iconWidget.TextureLinearFilter = true;
			button.Children.Add(iconWidget);
			return button;
		}
	}
}
