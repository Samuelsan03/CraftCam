using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Engine;
using Game;

namespace CraftCam
{
	public class CraftCamScreen : Screen
	{
		public ListPanelWidget m_blocksList;
		public BlockIconWidget m_previewIcon;
		public LabelWidget m_blockNameLabel;
		public Screen m_previousScreen;

		public CraftCamScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/CraftCamScreen");
			this.LoadContents(this, node);
			this.m_blocksList = this.Children.Find<ListPanelWidget>("BlocksList", true);
			this.m_previewIcon = this.Children.Find<BlockIconWidget>("PreviewIcon", true);
			this.m_blockNameLabel = this.Children.Find<LabelWidget>("BlockName", true);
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
		}

		public override void Enter(object[] parameters)
		{
			this.m_previousScreen = ScreensManager.PreviousScreen;
			if (this.m_blocksList.Items.Count == 0)
			{
				this.PopulateBlocksList();
			}
		}

		public override void Update()
		{
			if (base.Input.Back || base.Input.Cancel || this.Children.Find<ButtonWidget>("TopBar.Back", true).IsClicked)
			{
				ScreensManager.SwitchScreen(this.m_previousScreen, Array.Empty<object>());
			}
		}

		public void PopulateBlocksList()
		{
			List<KeyValuePair<int, int>> list = new List<KeyValuePair<int, int>>();
			foreach (Block block in BlocksManager.Blocks)
			{
				if (block == null)
				{
					continue;
				}
				foreach (int value in block.GetCreativeValues())
				{
					list.Add(new KeyValuePair<int, int>(block.GetDisplayOrder(value), value));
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
			if (list.Count > 0)
			{
				this.SelectBlock(list[0].Value);
			}
		}

		public void SelectBlock(int value)
		{
			Block block = BlocksManager.Blocks[Terrain.ExtractContents(value)];
			this.m_previewIcon.Value = value;
			this.m_blockNameLabel.Text = block.GetDisplayName(null, value);
		}
	}
}
