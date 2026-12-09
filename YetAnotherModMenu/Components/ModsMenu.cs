using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;
using YetAnotherModMenu.Framework;
using YetAnotherModMenu.Framework.Integrations;

namespace YetAnotherModMenu.Components;

internal sealed class ModsMenu : IClickableMenu
{
	private const int Gap = 24;
	private const int SearchHeight = 48;
	private const int FilterWidth = 220;

	private readonly ModCatalog catalog;
	private readonly TextBox search;
	private readonly ModList list;
	private readonly ModDetails details;
	private readonly Func<ModConfig> config;

	private readonly HashSet<ModGroup> expanded = new();
	private IReadOnlyList<object> topLevel = Array.Empty<object>();
	private bool? appliedGrouping;
	private ModFilter filter = ModFilter.All;
	private string appliedSearch = "";
	private int appliedRevision = -1;
	private Rectangle filterButton;

	public ModsMenu(ModCatalog catalog, ModIcons icons, GenericModConfigMenuIntegration? configMenu, Func<ModConfig> config)
	{
		this.catalog = catalog;
		this.config = config;
		this.search = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), null, Game1.smallFont, Game1.textColor);
		this.details = new ModDetails(
			catalog,
			icons,
			mod => configMenu?.HasConfig(mod) == true,
			this.SelectAnywhere,
			mod =>
			{
				Game1.playSound("bigSelect");
				configMenu!.OpenConfig(mod, this);
			}
		);
		this.list = new ModList(icons, this.details.Show, this.ToggleGroup);
		this.LayoutMenu();
		this.ApplyFilter();
	}

	private static bool OnTitleScreen => Game1.activeClickableMenu is TitleMenu;

	public void Back()
	{
		if (this.search.Selected)
		{
			this.search.Selected = false;
			return;
		}
		this.Close();
	}

	public void Close()
	{
		this.search.Selected = false;
		if (Game1.activeClickableMenu is TitleMenu title)
		{
			if (TitleMenu.subMenu == this)
			{
				title.backButtonPressed();
			}
			return;
		}
		this.exitThisMenu();
	}

	// The title screen shows its back button while this is true
	public override bool readyToClose()
	{
		return !this.search.Selected;
	}

	public override void update(GameTime time)
	{
		base.update(time);
		if (this.search.Text != this.appliedSearch || this.catalog.Revision != this.appliedRevision || this.config().GroupByFolder != this.appliedGrouping)
		{
			this.ApplyFilter();
		}
		this.details.Update();
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		Point point = new(x, y);
		this.search.Update();
		if (this.filterButton.Contains(point))
		{
			this.CycleFilter(1);
		}
		else if (this.list.Contains(point))
		{
			this.list.Click(point);
		}
		else if (this.details.Contains(point))
		{
			this.details.Click(point);
		}
	}

	public override void receiveRightClick(int x, int y, bool playSound = true)
	{
		if (this.filterButton.Contains(x, y))
		{
			this.CycleFilter(-1);
		}
	}

	public override void leftClickHeld(int x, int y)
	{
		this.list.Drag(y);
		this.details.Drag(y);
	}

	public override void releaseLeftClick(int x, int y)
	{
		this.list.Release();
		this.details.Release();
	}

	public override void receiveScrollWheelAction(int direction)
	{
		int steps = direction > 0 ? -1 : 1;
		Point mouse = new(Game1.getMouseX(), Game1.getMouseY());
		if (this.list.Contains(mouse))
		{
			this.list.Scroll(steps);
		}
		else if (this.details.Contains(mouse))
		{
			this.details.Scroll(steps * 3);
		}
	}

	public override void receiveKeyPress(Keys key)
	{
		if (this.search.Selected)
		{
			if (key is Keys.Escape or Keys.Enter)
			{
				this.search.Selected = false;
			}
			return;
		}

		switch (key)
		{
			case Keys.Up:
				this.list.Move(-1);
				break;
			case Keys.Down:
				this.list.Move(1);
				break;
			case Keys.Left:
				this.ExpandSelected(false);
				break;
			case Keys.Right:
				this.ExpandSelected(true);
				break;
			case Keys.PageUp:
				this.list.Move(-5);
				break;
			case Keys.PageDown:
				this.list.Move(5);
				break;
			default:
				if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
				{
					this.Close();
				}
				break;
		}
	}

	public override void receiveGamePadButton(Buttons button)
	{
		switch (button)
		{
			// The title screen handles B itself
			case Buttons.B when !OnTitleScreen:
				this.Back();
				break;
			case Buttons.DPadUp or Buttons.LeftThumbstickUp:
				this.list.Move(-1);
				break;
			case Buttons.DPadDown or Buttons.LeftThumbstickDown:
				this.list.Move(1);
				break;
			case Buttons.DPadLeft or Buttons.LeftThumbstickLeft:
				this.ExpandSelected(false);
				break;
			case Buttons.DPadRight or Buttons.LeftThumbstickRight:
				this.ExpandSelected(true);
				break;
			case Buttons.LeftShoulder:
				this.CycleFilter(-1);
				break;
			case Buttons.RightShoulder:
				this.CycleFilter(1);
				break;
			case Buttons.RightThumbstickUp:
				this.details.Scroll(-1);
				break;
			case Buttons.RightThumbstickDown:
				this.details.Scroll(1);
				break;
		}
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		this.LayoutMenu();
	}

	protected override void cleanupBeforeExit()
	{
		this.search.Selected = false;
		base.cleanupBeforeExit();
	}

	public override void draw(SpriteBatch b)
	{
		Point mouse = new(Game1.getMouseX(), Game1.getMouseY());
		b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.75f);

		drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);

		this.search.Draw(b);
		if (!this.search.Selected && string.IsNullOrEmpty(this.search.Text))
		{
			DrawHelper.MutedText(b, I18n.Search_Placeholder(), new Vector2(this.search.X + 16, this.search.Y + 12));
		}
		DrawHelper.Button(b, DrawHelper.Fit(this.FilterLabel(), this.filterButton.Width - 24), this.filterButton, mouse);

		this.list.Draw(b, mouse);
		this.details.Draw(b, mouse);

		// A config menu opened in game draws on top as a child menu
		if (this.GetChildMenu() is not null)
		{
			return;
		}
		if ((this.details.HoverText(mouse) ?? this.list.HoverText(mouse)) is { } hover)
		{
			drawHoverText(b, string.Join("\n", DrawHelper.Wrap(hover, 640)), Game1.smallFont);
		}
		if (!OnTitleScreen)
		{
			this.drawMouse(b);
		}
	}

	private void LayoutMenu()
	{
		// Room for the title screen's back button below
		int top = 48;
		int bottom = OnTitleScreen ? 156 : 48;
		int available = Game1.uiViewport.Height - top - bottom;
		int menuWidth = Math.Min(1400, Game1.uiViewport.Width - 64);
		int menuHeight = Math.Min(920, available);
		this.initialize((Game1.uiViewport.Width - menuWidth) / 2, top + (available - menuHeight) / 2, menuWidth, menuHeight);

		Rectangle inner = new(this.xPositionOnScreen + 40, this.yPositionOnScreen + 40, this.width - 80, this.height - 80);
		int listWidth = Math.Clamp(inner.Width * 2 / 5, 420, 560);

		this.search.X = inner.X;
		this.search.Y = inner.Y;
		this.search.Width = listWidth - FilterWidth - 12;
		this.search.Height = SearchHeight;
		this.filterButton = new Rectangle(this.search.X + this.search.Width + 12, inner.Y, FilterWidth, SearchHeight);

		this.list.SetBounds(new Rectangle(inner.X, inner.Y + SearchHeight + 20, listWidth, inner.Height - SearchHeight - 20));
		this.details.SetBounds(new Rectangle(inner.X + listWidth + Gap, inner.Y, inner.Width - listWidth - Gap, inner.Height));
	}

	private void CycleFilter(int direction)
	{
		int count = Enum.GetValues<ModFilter>().Length;
		this.filter = (ModFilter)(((int)this.filter + direction + count) % count);
		Game1.playSound("shwip");
		this.ApplyFilter();
	}

	private string FilterLabel()
	{
		return this.filter switch
		{
			ModFilter.Updates => I18n.Filter_Updates(this.catalog.Mods.Count(IsUpdate)),
			ModFilter.Code => I18n.Filter_Code(),
			ModFilter.ContentPacks => I18n.Filter_ContentPacks(),
			ModFilter.Included => I18n.Filter_Included(),
			_ => I18n.Filter_All(),
		};
	}

	private void ApplyFilter()
	{
		this.appliedSearch = this.search.Text;
		this.appliedRevision = this.catalog.Revision;
		if (this.config().GroupByFolder != this.appliedGrouping)
		{
			this.appliedGrouping = this.config().GroupByFolder;
			this.topLevel = TopLevel(this.catalog, this.appliedGrouping.Value);
		}
		string query = this.appliedSearch.Trim();

		List<ListItem> items = new();
		foreach (object entry in this.topLevel)
		{
			if (entry is InstalledMod mod)
			{
				if (this.MatchesFilter(mod) && Matches(mod, query))
				{
					items.Add(new ModItem(mod, TreeLine.None));
				}
				continue;
			}

			ModGroup group = (ModGroup)entry;
			bool groupMatches = query.Length > 0 && group.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase);
			List<InstalledMod> mods = group.Mods.Where(mod => this.MatchesFilter(mod) && (groupMatches || Matches(mod, query))).ToList();
			if (mods.Count == 0)
			{
				continue;
			}
			items.Add(new GroupItem(group, this.IsExpanded(group)));
			if (this.IsExpanded(group))
			{
				items.AddRange(mods.Select((mod, i) => new ModItem(mod, i == mods.Count - 1 ? TreeLine.LastBranch : TreeLine.Branch)));
			}
		}
		this.list.SetItems(items);
	}

	// Searching and filtering open every group so the matching mods show
	private bool AutoExpand => this.appliedSearch.Trim().Length > 0 || this.filter != ModFilter.All;

	private bool IsExpanded(ModGroup group)
	{
		return this.AutoExpand || this.expanded.Contains(group);
	}

	private void ToggleGroup(ModGroup group)
	{
		if (this.AutoExpand)
		{
			return;
		}
		Game1.playSound("shwip");
		if (!this.expanded.Remove(group))
		{
			this.expanded.Add(group);
		}
		this.ApplyFilter();
	}

	private void ExpandSelected(bool expand)
	{
		switch (this.list.Selected)
		{
			case GroupItem { Group: var group } when this.IsExpanded(group) != expand:
				this.ToggleGroup(group);
				break;
			case ModItem { Tree: not TreeLine.None, Mod: var mod } when !expand:
				Game1.playSound("shiny4");
				this.list.Select(this.catalog.GroupOf(mod));
				break;
		}
	}

	// The game and SMAPI first, then mods and groups by name
	private static IReadOnlyList<object> TopLevel(ModCatalog catalog, bool grouped)
	{
		List<object> entries = catalog.Mods.Where(mod => mod.Kind is ModKind.Game or ModKind.Smapi).Cast<object>().ToList();
		IEnumerable<ModGroup> groups = grouped ? catalog.Groups : Array.Empty<ModGroup>();
		entries.AddRange(
			catalog.Mods.Where(mod => mod.Kind is not (ModKind.Game or ModKind.Smapi) && (!grouped || catalog.GroupOf(mod) is null))
				.Select(mod => (mod.Name, Entry: (object)mod))
				.Concat(groups.Select(group => (group.Name, Entry: (object)group)))
				.OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
				.Select(entry => entry.Entry)
		);
		return entries;
	}

	private bool MatchesFilter(InstalledMod mod)
	{
		return this.filter switch
		{
			ModFilter.Updates => IsUpdate(mod),
			ModFilter.Code => mod.Kind == ModKind.Code && !mod.IsPartOfSmapi,
			ModFilter.ContentPacks => mod.Kind == ModKind.ContentPack,
			ModFilter.Included => mod.Kind == ModKind.Game || mod.IsPartOfSmapi,
			_ => true,
		};
	}

	private static bool IsUpdate(InstalledMod mod)
	{
		return mod.Update.State == UpdateState.UpdateAvailable;
	}

	private static bool Matches(InstalledMod mod, string query)
	{
		return query.Length == 0
			|| mod.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
			|| mod.Author.Contains(query, StringComparison.CurrentCultureIgnoreCase)
			|| mod.UniqueId.Contains(query, StringComparison.OrdinalIgnoreCase);
	}

	// Details can link to mods the current filter hides
	private void SelectAnywhere(InstalledMod mod)
	{
		if (!this.list.Shows(mod) && this.catalog.GroupOf(mod) is { } group && !this.IsExpanded(group))
		{
			this.expanded.Add(group);
			this.ApplyFilter();
		}
		if (!this.list.Shows(mod))
		{
			this.filter = ModFilter.All;
			this.search.Text = "";
			this.ApplyFilter();
		}
		this.list.Select(mod);
	}
}
