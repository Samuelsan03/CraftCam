using System;
using System.Xml.Linq;
using Engine;
using Game;

namespace CraftCam
{
	public class CraftCamMenuScreen : Screen
	{
		public ButtonWidget m_blocksButton;
		public ButtonWidget m_creaturesButton;
		public Screen m_previousScreen;

		public CraftCamMenuScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/CraftCamMenuScreen");
			this.LoadContents(this, node);
			this.m_blocksButton = this.Children.Find<ButtonWidget>("BlocksButton", true);
			this.m_creaturesButton = this.Children.Find<ButtonWidget>("CreaturesButton", true);
			this.m_blocksButton.Text = LanguageControl.Get(new string[] { "ContentWidgets", "CraftCamScreen", "7", ((int)CraftCamScreen.CraftCamMode.Blocks).ToString() });
			this.m_creaturesButton.Text = LanguageControl.Get(new string[] { "ContentWidgets", "CraftCamScreen", "7", ((int)CraftCamScreen.CraftCamMode.Creatures).ToString() });
		}

		public override void Enter(object[] parameters)
		{
			// Solo guardar el anterior si no es CraftCam, si no el atras entra en bucle.
			if (!(ScreensManager.PreviousScreen is CraftCamScreen))
			{
				this.m_previousScreen = ScreensManager.PreviousScreen;
			}
		}

		public override void Update()
		{
			if (this.m_blocksButton.IsClicked)
			{
				this.OpenCraftCam(CraftCamScreen.CraftCamMode.Blocks);
			}

			if (this.m_creaturesButton.IsClicked)
			{
				this.OpenCraftCam(CraftCamScreen.CraftCamMode.Creatures);
			}

			if (base.Input.Back || base.Input.Cancel || this.Children.Find<ButtonWidget>("TopBar.Back", true).IsClicked)
			{
				ScreensManager.SwitchScreen(this.m_previousScreen, Array.Empty<object>());
			}
		}

		public void OpenCraftCam(CraftCamScreen.CraftCamMode mode)
		{
			if (!ScreensManager.m_screens.ContainsKey("CraftCam"))
			{
				ScreensManager.m_screens["CraftCam"] = new CraftCamScreen();
			}
			ScreensManager.SwitchScreen("CraftCam", new object[] { mode });
		}
	}
}
