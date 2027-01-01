using Engine;
using Game;

namespace CraftCam
{
	public class CraftCamModLoader : ModLoader
	{
		public override void __ModInitialize()
		{
			ModsManager.RegisterHook("OnMainMenuScreenCreated", this);
		}

		public override void OnMainMenuScreenCreated(MainMenuScreen mainMenuScreen, StackPanelWidget leftBottomBar, StackPanelWidget rightBottomBar)
		{
			if (rightBottomBar != null && rightBottomBar.Children.Find<BevelledButtonWidget>("CraftCamButton", false) == null)
			{
				rightBottomBar.Children.Add(CreateCraftCamButton());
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
