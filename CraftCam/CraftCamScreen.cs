using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Engine;
using Engine.Graphics;
using Engine.Media;
using Game;
using System.Globalization;
using System.Text;

namespace CraftCam
{
	public class CraftCamScreen : Screen
	{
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
		public ButtonWidget m_exportButton;
		public ButtonWidget m_exportAllButton;
		public Screen m_previousScreen;
		public int m_selectedValue;
		public int[] m_exportSizes = new int[] { 128, 256, 512, 1024, 2048 };
		public int m_exportSizeIndex = 2;
		public int m_backgroundIndex;

		public const string ExportDir = "app:/CraftCam/BlockIcons";

		public CraftCamScreen()
		{
			XElement node = ContentManager.Get<XElement>("Screens/CraftCamScreen");
			this.LoadContents(this, node);
			this.m_blocksList = this.Children.Find<ListPanelWidget>("BlocksList", true);
			this.m_previewIcon = this.Children.Find<BlockIconWidget>("PreviewIcon", true);
			this.m_blockNameLabel = this.Children.Find<LabelWidget>("BlockName", true);
			this.m_sizeButton = this.Children.Find<ButtonWidget>("SizeButton", true);
			this.m_backgroundButton = this.Children.Find<ButtonWidget>("BackgroundButton", true);
			this.m_exportButton = this.Children.Find<ButtonWidget>("ExportButton", true);
			this.m_exportAllButton = this.Children.Find<ButtonWidget>("ExportAllButton", true);
			this.m_searchBox = this.Children.Find<TextBoxWidget>("SearchBox", true);
			this.m_categoriesList = this.Children.Find<ListPanelWidget>("CategoriesList", true);
			this.m_blocksCountLabel = this.Children.Find<LabelWidget>("BlocksCount", true);
			this.m_previewBackground = this.Children.Find<BevelledRectangleWidget>("PreviewBackground", true);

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
			this.m_categories.Add(null);
			this.m_categories.AddRange(BlocksManager.Categories);
			this.m_searchBox.TextChanged += delegate (TextBoxWidget textBox)
			{
				this.PopulateBlocksList();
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
			this.UpdateExportButtonsText();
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
			if (this.m_sizeButton.IsClicked)
			{
				this.m_exportSizeIndex = (this.m_exportSizeIndex + 1) % this.m_exportSizes.Length;
				this.UpdateExportButtonsText();
			}

			if (this.m_backgroundButton.IsClicked)
			{
				this.m_backgroundIndex = (this.m_backgroundIndex + 1) % 2;
				this.UpdateExportButtonsText();
			}

			// Exportar bloque seleccionado.
			if (this.m_exportButton.IsClicked)
			{
				try
				{
					string path = this.ExportBlockIcon(this.m_selectedValue);

					DialogsManager.ShowDialog(null, new MessageDialog(
						"CraftCam",
						string.Format(LanguageControl.Get("CraftCamScreen", 7), path),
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
					int count = this.ExportAllBlockIcons();

					DialogsManager.ShowDialog(null, new MessageDialog(
						"CraftCam",
						string.Format(LanguageControl.Get("CraftCamScreen", 8), count, ExportDir),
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

				foreach (int value in block.GetCreativeValues())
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
	LanguageControl.Get("CraftCamScreen", (this.m_backgroundIndex == 0) ? 5 : 6));

			// Actualizar fondo del visor.
			this.m_previewBackground.CenterColor =
				(this.m_backgroundIndex == 1)
				? Color.Black
				: new Color(0, 0, 0, 140);
		}

		public Color GetBackgroundColor()
		{
			if (this.m_backgroundIndex == 1)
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
			if (!Storage.DirectoryExists("app:/CraftCam"))
			{
				Storage.CreateDirectory("app:/CraftCam");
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
			filename += (this.m_backgroundIndex == 0) ? "_transparent" : "_black";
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
			using (Stream stream = Storage.OpenFile(path, OpenFileMode.Create))
			{
				Image.Save(renderTarget.GetData(new Rectangle(0, 0, renderTarget.Width, renderTarget.Height)), stream, ImageFileFormat.Png, this.m_backgroundIndex == 0, false);
			}
			return path;
		}
	}
}
