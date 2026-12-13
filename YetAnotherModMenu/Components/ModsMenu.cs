using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;
using YetAnotherModMenu.Components.Details;
using YetAnotherModMenu.Components.List;
using YetAnotherModMenu.Framework;
using YetAnotherModMenu.Framework.Integrations.GenericModConfigMenu;
using YetAnotherModMenu.Framework.Mods;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu.Components;

internal sealed class ModsMenu : IClickableMenu
{
	private const int Gap = 24;
	private const int SearchHeight = 48;
	private const int ButtonIconScale = 2;
	private const int TitleY = 32;
	private const int TitleHeight = 70;

	// Kept until the game closes, so the menu opens in the order it was left in
	private static ModSort sort;
	private static ModSort? defaultSort;

	private readonly ModCatalog catalog;
	private readonly TextBox search;
	private readonly ModList list;
	private readonly ModDetails details;
	private readonly Func<ModConfig> config;

	private readonly HashSet<ModGroup> expanded = new();
	private IReadOnlyList<object> topLevel = Array.Empty<object>();
	private bool? appliedGrouping;
	private ModSort? appliedSort;
	private ModFilter filter;
	private string appliedSearch = "";
	private int appliedRevision = -1;
	private Rectangle filterButton;
	private Rectangle sortButton;
	private FocusArea focus = FocusArea.List;

	public ModsMenu(ModCatalog catalog, ModIcons icons, GenericModConfigMenuIntegration? configMenu, Func<ModConfig> config)
	{
		this.catalog = catalog;
		this.config = config;
		if (config().DefaultSort != defaultSort)
		{
			defaultSort = config().DefaultSort;
			sort = defaultSort.Value;
		}
		this.filter = config().DefaultFilter;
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
		if (Game1.options.SnappyMenus)
		{
			this.snapToDefaultClickableComponent();
		}
	}

	private enum FocusArea
	{
		Search,
		Filter,
		Sort,
		List,
		Details,
	}

	private static bool OnTitleScreen => Game1.activeClickableMenu is TitleMenu;

	public void Back()
	{
		if (this.search.Selected)
		{
			this.search.Selected = false;
			return;
		}
		if (Game1.options.gamepadControls && this.focus == FocusArea.Details)
		{
			this.SetFocus(FocusArea.List);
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

		// Without a keyboard the search box is only selected while the game's on-screen keyboard is open
		if (Game1.options.gamepadControls && Game1.textEntry is null)
		{
			this.search.Selected = false;
		}
		if (this.focus == FocusArea.Details && !this.details.KeepFocusVisible())
		{
			this.focus = FocusArea.List;
		}
		// Keeps the cursor on the focus while the list and details move under it
		if (Game1.options.SnappyMenus && Game1.textEntry is null)
		{
			this.snapCursorToCurrentSnappedComponent();
		}
	}

	// Keeps the focus where it was, like on the Configure button when coming back from a config menu
	public override void snapToDefaultClickableComponent()
	{
		if (this.focus == FocusArea.Details && !this.details.KeepFocusVisible())
		{
			this.focus = FocusArea.List;
		}
		if (this.focus == FocusArea.List && this.list.Selected is null)
		{
			this.focus = FocusArea.Search;
		}
		this.snapCursorToCurrentSnappedComponent();
	}

	public override void snapCursorToCurrentSnappedComponent()
	{
		if (this.FocusBounds() is not { } bounds)
		{
			return;
		}
		Point cursor = new(bounds.Right - bounds.Width / 4, bounds.Bottom - bounds.Height / 4);
		if (Math.Abs(Game1.getMouseX(ui_scale: true) - cursor.X) > 1 || Math.Abs(Game1.getMouseY(ui_scale: true) - cursor.Y) > 1)
		{
			Game1.setMousePosition(cursor, ui_scale: true);
		}
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		if (IsHeldRepeat(Buttons.A))
		{
			return;
		}
		if (Game1.options.SnappyMenus)
		{
			if (this.focus == FocusArea.Search)
			{
				this.OpenSearch();
				return;
			}
			// The cursor rests on the scroll bar while no link or button is in view
			if (this.focus == FocusArea.Details && !this.details.HasControllerTarget)
			{
				return;
			}
		}

		Point point = new(x, y);
		this.search.Update();
		if (this.filterButton.Contains(point))
		{
			this.CycleFilter(1);
		}
		else if (this.sortButton.Contains(point))
		{
			this.CycleSort(1);
		}
		else if (this.list.Contains(point))
		{
			this.list.Click(point);
			// A on a group opens or closes it instead
			if (Game1.options.SnappyMenus && this.focus == FocusArea.List && this.list.Selected is ModItem && this.details.EnterFocus() && this.details.HasControllerTarget)
			{
				this.SetFocus(FocusArea.Details);
			}
		}
		else if (this.details.Contains(point))
		{
			this.details.Click(point);
		}
	}

	public override void receiveRightClick(int x, int y, bool playSound = true)
	{
		if (IsHeldRepeat(Buttons.X))
		{
			return;
		}
		if (this.filterButton.Contains(x, y))
		{
			this.CycleFilter(-1);
		}
		else if (this.sortButton.Contains(x, y))
		{
			this.CycleSort(-1);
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
		// The right stick always scrolls the details, the list follows the selection
		if (Game1.options.SnappyMenus)
		{
			this.details.Scroll(steps);
			return;
		}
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

		// The game passes gamepad buttons on as the keys they're bound to as well, and repeats held directions
		if (Game1.options.gamepadControls)
		{
			if (Game1.options.SnappyMenus && Direction(key) is { } direction)
			{
				this.MoveFocus(direction);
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
			// The title screen's B is handled in ModEntry
			case Buttons.B when !OnTitleScreen:
				this.Back();
				break;
			case Buttons.Start:
				this.Close();
				break;
			case Buttons.Y:
				this.OpenSearch();
				break;
			case Buttons.LeftShoulder:
				this.CycleFilter(-1);
				break;
			case Buttons.RightShoulder:
				this.CycleFilter(1);
				break;
			case Buttons.LeftTrigger:
				this.PageList(-5);
				break;
			case Buttons.RightTrigger:
				this.PageList(5);
				break;
		}

		// Controller-style menus move through receiveKeyPress instead, and the left stick moves the cursor without them
		if (!Game1.options.SnappyMenus)
		{
			switch (button)
			{
				case Buttons.DPadUp:
					this.list.Move(-1);
					break;
				case Buttons.DPadDown:
					this.list.Move(1);
					break;
				case Buttons.DPadLeft:
					this.ExpandSelected(false);
					break;
				case Buttons.DPadRight:
					this.ExpandSelected(true);
					break;
			}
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

		string title = I18n.Menu_Title();
		int titleWidth = Math.Clamp(SpriteText.getWidthOfString(title) + 64, 864, Game1.uiViewport.Width);
		drawTextureBox(b, (Game1.uiViewport.Width - titleWidth) / 2, TitleY, titleWidth, TitleHeight, Color.White);
		SpriteText.drawString(b, title, (Game1.uiViewport.Width - SpriteText.getWidthOfString(title)) / 2, TitleY + 12);

		drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);

		this.search.Draw(b);
		if (!this.search.Selected && string.IsNullOrEmpty(this.search.Text))
		{
			DrawHelper.MutedText(b, I18n.Search_Placeholder(), new Vector2(this.search.X + 16, this.search.Y + 12));
		}
		DrawIconButton(b, this.filterButton, this.FilterIcon(), mouse);
		DrawIconButton(b, this.sortButton, SortIcon(), mouse);

		this.list.Draw(b, mouse);
		this.details.Draw(b, mouse);

		// A config menu opened in game draws on top as a child menu
		if (this.GetChildMenu() is not null)
		{
			return;
		}
		if ((this.details.HoverText(mouse) ?? this.list.HoverText(mouse) ?? this.ButtonHoverText(mouse)) is { } hover)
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
		// Room for the title above and the title screen's back button below
		int top = TitleY + TitleHeight + 12;
		int bottom = OnTitleScreen ? 156 : 48;
		int available = Game1.uiViewport.Height - top - bottom;
		int menuWidth = Math.Min(1400, Game1.uiViewport.Width - 64);
		int menuHeight = Math.Min(920, available);
		this.initialize((Game1.uiViewport.Width - menuWidth) / 2, top + (available - menuHeight) / 2, menuWidth, menuHeight);

		Rectangle inner = new(this.xPositionOnScreen + 40, this.yPositionOnScreen + 40, this.width - 80, this.height - 80);
		int listWidth = Math.Clamp(inner.Width * 2 / 5, 420, 560);

		this.search.X = inner.X;
		this.search.Y = inner.Y;
		this.search.Width = listWidth - SearchHeight * 2 - 24;
		this.search.Height = SearchHeight;
		this.filterButton = new Rectangle(this.search.X + this.search.Width + 12, inner.Y, SearchHeight, SearchHeight);
		this.sortButton = new Rectangle(this.filterButton.Right + 12, inner.Y, SearchHeight, SearchHeight);

		this.list.SetBounds(new Rectangle(inner.X, inner.Y + SearchHeight + 20, listWidth, inner.Height - SearchHeight - 20));
		this.details.SetBounds(new Rectangle(inner.X + listWidth + Gap, inner.Y, inner.Width - listWidth - Gap, inner.Height));
	}

	private static void DrawIconButton(SpriteBatch b, Rectangle area, Rectangle icon, Point mouse)
	{
		DrawHelper.Button(b, "", area, mouse);
		int width = icon.Width * ButtonIconScale;
		int height = icon.Height * ButtonIconScale;
		b.Draw(Game1.content.Load<Texture2D>(Sprites.Icons.Asset), new Rectangle(area.Center.X - width / 2, area.Center.Y - height / 2, width, height), icon, Color.White);
	}

	// The game keeps clicking while A or X is held
	private static bool IsHeldRepeat(Buttons button)
	{
		return Game1.options.gamepadControls && Game1.oldPadState.IsButtonDown(button);
	}

	private static int? Direction(Keys key)
	{
		if (Game1.options.doesInputListContain(Game1.options.moveUpButton, key))
		{
			return 0;
		}
		if (Game1.options.doesInputListContain(Game1.options.moveRightButton, key))
		{
			return 1;
		}
		if (Game1.options.doesInputListContain(Game1.options.moveDownButton, key))
		{
			return 2;
		}
		if (Game1.options.doesInputListContain(Game1.options.moveLeftButton, key))
		{
			return 3;
		}
		return null;
	}

	/// <summary>Moves the controller in the game's direction: 0 is up, then clockwise.</summary>
	private void MoveFocus(int direction)
	{
		switch (this.focus)
		{
			case FocusArea.Search:
				if (direction == 1)
				{
					this.SetFocus(FocusArea.Filter);
				}
				else if (direction == 2 && this.list.Selected is not null)
				{
					this.SetFocus(FocusArea.List);
				}
				break;

			case FocusArea.Filter:
				if (direction == 3)
				{
					this.SetFocus(FocusArea.Search);
				}
				else if (direction == 1)
				{
					this.SetFocus(FocusArea.Sort);
				}
				else if (direction == 2 && this.list.Selected is not null)
				{
					this.SetFocus(FocusArea.List);
				}
				break;

			case FocusArea.Sort:
				if (direction == 3)
				{
					this.SetFocus(FocusArea.Filter);
				}
				else if (direction == 1)
				{
					this.EnterDetails(this.sortButton);
				}
				else if (direction == 2 && this.list.Selected is not null)
				{
					this.SetFocus(FocusArea.List);
				}
				break;

			case FocusArea.List:
				if (direction == 0 && !this.list.Move(-1))
				{
					this.SetFocus(FocusArea.Search);
				}
				else if (direction == 2)
				{
					this.list.Move(1);
				}
				else if (direction == 3)
				{
					this.ExpandSelected(false);
				}
				else if (direction == 1 && this.list.Selected is GroupItem { Group: var group } && !this.IsExpanded(group))
				{
					this.ToggleGroup(group);
				}
				else if (direction == 1 && this.list.SelectedBounds is { } card)
				{
					this.EnterDetails(card);
				}
				break;

			case FocusArea.Details:
				if (!this.details.MoveFocus(direction) && direction == 3)
				{
					this.SetFocus(FocusArea.List);
				}
				break;
		}
	}

	private void SetFocus(FocusArea area)
	{
		if (area != this.focus)
		{
			Game1.playSound("shiny4");
			this.focus = area;
		}
	}

	private void EnterDetails(Rectangle from)
	{
		if (this.details.EnterFocus(from))
		{
			this.SetFocus(FocusArea.Details);
		}
	}

	private Rectangle? FocusBounds()
	{
		return this.focus switch
		{
			FocusArea.Search => new Rectangle(this.search.X, this.search.Y, this.search.Width, this.search.Height),
			FocusArea.Filter => this.filterButton,
			FocusArea.Sort => this.sortButton,
			FocusArea.List => this.list.SelectedBounds,
			_ => this.details.ControllerFocus,
		};
	}

	private void PageList(int delta)
	{
		this.list.Move(delta);
		if (this.list.Selected is not null)
		{
			this.focus = FocusArea.List;
		}
	}

	private void OpenSearch()
	{
		this.focus = FocusArea.Search;
		this.search.Selected = true;
		Game1.showTextEntry(this.search);
	}

	private void CycleFilter(int direction)
	{
		int count = Enum.GetValues<ModFilter>().Length;
		this.filter = (ModFilter)(((int)this.filter + direction + count) % count);
		Game1.playSound("shwip");
		this.ApplyFilter();
	}

	private void CycleSort(int direction)
	{
		int count = Enum.GetValues<ModSort>().Length;
		sort = (ModSort)(((int)sort + direction + count) % count);
		Game1.playSound("shwip");
		this.ApplyFilter();
	}

	private string? ButtonHoverText(Point mouse)
	{
		if (this.filterButton.Contains(mouse))
		{
			string name = FilterName(this.filter);
			if (this.filter == ModFilter.Updates)
			{
				name = I18n.Filter_Count(name, this.catalog.Mods.Count(IsUpdate));
			}
			return I18n.Filter_Label(this.filter == this.config().DefaultFilter ? I18n.Filter_Default(name) : name);
		}
		if (this.sortButton.Contains(mouse))
		{
			string name = SortName(sort);
			return I18n.Sort_Label(sort == this.config().DefaultSort ? I18n.Sort_Default(name) : name);
		}
		return null;
	}

	public static string FilterName(ModFilter filter)
	{
		return filter switch
		{
			ModFilter.Updates => I18n.Filter_Updates(),
			ModFilter.Code => I18n.Filter_Code(),
			ModFilter.ContentPacks => I18n.Filter_ContentPacks(),
			_ => I18n.Filter_All(),
		};
	}

	public static string SortName(ModSort sort)
	{
		return sort switch
		{
			ModSort.Author => I18n.Sort_Author(),
			ModSort.Installed => I18n.Sort_Installed(),
			_ => I18n.Sort_Name(),
		};
	}

	private Rectangle FilterIcon()
	{
		return this.filter switch
		{
			ModFilter.Updates => Sprites.Icons.UpdateAvailable,
			ModFilter.Code => Sprites.Icons.CodeMod,
			ModFilter.ContentPacks => Sprites.Icons.ContentPack,
			_ => Sprites.Icons.AllMods,
		};
	}

	private static Rectangle SortIcon()
	{
		return sort switch
		{
			ModSort.Author => Sprites.Icons.SortAuthor,
			ModSort.Installed => Sprites.Icons.SortInstalled,
			_ => Sprites.Icons.Sort,
		};
	}

	private void ApplyFilter()
	{
		this.appliedSearch = this.search.Text;
		this.appliedRevision = this.catalog.Revision;
		if (this.config().GroupByFolder != this.appliedGrouping || sort != this.appliedSort)
		{
			this.appliedGrouping = this.config().GroupByFolder;
			this.appliedSort = sort;
			this.topLevel = TopLevel(this.catalog, this.appliedGrouping.Value, sort);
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
			List<InstalledMod> mods = Sort(group.Mods.Where(mod => this.MatchesFilter(mod) && (groupMatches || Matches(mod, query))), sort).ToList();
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

	// The game and SMAPI first, then mods and groups in the chosen order
	private static IReadOnlyList<object> TopLevel(ModCatalog catalog, bool grouped, ModSort sort)
	{
		List<object> entries = catalog.Mods.Where(mod => mod.Kind is ModKind.Game or ModKind.Smapi).Cast<object>().ToList();
		IEnumerable<ModGroup> groups = grouped ? catalog.Groups : Array.Empty<ModGroup>();
		IEnumerable<object> mods = catalog.Mods.Where(mod => mod.Kind is not (ModKind.Game or ModKind.Smapi) && (!grouped || catalog.GroupOf(mod) is null));
		entries.AddRange(Sort(mods.Concat(groups), sort));
		return entries;
	}

	private static IEnumerable<T> Sort<T>(IEnumerable<T> entries, ModSort sort)
		where T : class
	{
		StringComparer text = StringComparer.CurrentCultureIgnoreCase;
		return sort switch
		{
			ModSort.Author => entries.OrderBy(AuthorOf, text).ThenBy(NameOf, text),
			ModSort.Installed => entries.OrderByDescending(InstalledOf).ThenBy(NameOf, text),
			_ => entries.OrderBy(NameOf, text),
		};
	}

	private static string NameOf(object entry)
	{
		return entry is ModGroup group ? group.Name : ((InstalledMod)entry).Name;
	}

	// A group goes with the author of most of its mods
	private static string AuthorOf(object entry)
	{
		return entry is ModGroup group
			? group.Mods.GroupBy(mod => mod.Author, StringComparer.CurrentCultureIgnoreCase).MaxBy(authors => authors.Count())!.Key
			: ((InstalledMod)entry).Author;
	}

	private static DateTime InstalledOf(object entry)
	{
		return entry is ModGroup group ? group.Mods.Max(mod => mod.Installed) : ((InstalledMod)entry).Installed;
	}

	// SMAPI counts as a C# mod, the game only shows with every mod
	private bool MatchesFilter(InstalledMod mod)
	{
		return this.filter switch
		{
			ModFilter.Updates => IsUpdate(mod),
			ModFilter.Code => mod.Kind is ModKind.Code or ModKind.Smapi,
			ModFilter.ContentPacks => mod.Kind == ModKind.ContentPack,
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
