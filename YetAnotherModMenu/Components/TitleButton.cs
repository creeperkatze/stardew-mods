using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using YetAnotherModMenu.Framework.Mods;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu.Components;

/// <summary>A button in the title screen's bottom left corner, styled like its About and Language buttons.</summary>
internal sealed class TitleButton
{
	private const float Scale = 3f;
	private const int Left = 36;
	private const int ButtonGap = 23;
	private const int IconGap = 2;

	// Away from the game's IDs and Generic Mod Config Menu's 509800
	private const int ControllerId = 4_096_210;

	private readonly IGameContentHelper content;
	private readonly IReflectionHelper reflection;
	private readonly List<(Rectangle Area, int Gap)> takenAreas = new();
	private readonly ClickableTextureComponent button;
	private readonly Status status;
	private bool snapWhenShown;

	// The highest quitTimer seen in the current fade, since the game doesn't expose the value it starts at
	private int quitStart;

	public TitleButton(IGameContentHelper content, IReflectionHelper reflection, IModRegistry registry, ModCatalog catalog)
	{
		this.content = content;
		this.reflection = reflection;
		this.status = new Status(catalog);
		this.button = new ClickableTextureComponent(Rectangle.Empty, null, Sprites.TitleButton.Normal, Scale)
		{
			myID = ControllerId,
		};

		// These mods put their buttons at fixed places in the same corner
		bool genericModConfigMenu = registry.IsLoaded("spacechase0.GenericModConfigMenu");
		if (genericModConfigMenu)
		{
			this.takenAreas.Add((new Rectangle(Left, -100, 81, 75), ButtonGap));
		}
		bool modUpdateMenu = registry.IsLoaded("cat.modupdatemenu");
		if (modUpdateMenu)
		{
			this.takenAreas.Add((new Rectangle(Left, -198, 81, 75), ButtonGap));
			// Its status icons stick out above its button
			this.takenAreas.Add((new Rectangle(Left - 16, -223, 118, 48), IconGap));
		}
		if (registry.IsLoaded("Becks723.FontSettings"))
		{
			// It places its button above Generic Mod Config Menu's and Mod Update Menu's, but only counts them if Generic Mod Config Menu is loaded
			int slot = !genericModConfigMenu ? 1 : modUpdateMenu ? 3 : 2;
			this.takenAreas.Add((new Rectangle(Left, -99 * slot, 81, 75), ButtonGap));
		}
		if (registry.IsLoaded("Pickysaurus.NexusModsButton"))
		{
			// Same as Font Settings, it only counts Mod Update Menu if Generic Mod Config Menu is loaded
			int top = !genericModConfigMenu ? 98 : modUpdateMenu ? 298 : 198;
			this.takenAreas.Add((new Rectangle(Left, -top, 81, 75), ButtonGap));
		}
		if (registry.IsLoaded("GilarF.ModSettingsTab"))
		{
			// Its default place, which can be changed in its config
			this.takenAreas.Add((new Rectangle(48, -198, 81, 75), ButtonGap));
		}
	}

	public static bool IsVisible(TitleMenu title)
	{
		return TitleMenu.subMenu is null
			&& title.titleButtonsTexture is not null
			&& title.titleInPosition
			&& !title.isTransitioningButtons
			&& !title.transitioningCharacterCreationMenu;
	}

	public bool Contains(Point point)
	{
		return this.button.containsPoint(point.X, point.Y);
	}

	/// <summary>Whether the title screen is fading out to close the game, when it ignores clicks.</summary>
	public bool IsQuitting(TitleMenu title)
	{
		return this.QuitTimer(title) > 0;
	}

	/// <summary>Moves the controller back onto the button once it shows again, like the title screen does for its About button.</summary>
	public void SnapWhenShown()
	{
		this.snapWhenShown = true;
	}

	public void Hide(TitleMenu title)
	{
		title.allClickableComponents?.Remove(this.button);
	}

	public void Update(TitleMenu title)
	{
		this.button.bounds = this.Bounds();
		this.LinkControllerNavigation(title);

		int x = Game1.getMouseX();
		int y = Game1.getMouseY();
		bool hovered = !this.IsQuitting(title) && this.button.containsPoint(x, y);
		if (hovered && this.button.sourceRect != Sprites.TitleButton.Hover)
		{
			Game1.playSound("Cowboy_Footstep");
		}
		this.button.sourceRect = hovered ? Sprites.TitleButton.Hover : Sprites.TitleButton.Normal;
		this.button.tryHover(x, y, 0.25f);
	}

	public void Draw(SpriteBatch b, TitleMenu title)
	{
		// The title screen fades to black over its own buttons when quitting, but this is drawn after it
		int quitTimer = this.QuitTimer(title);
		this.quitStart = quitTimer > 0 ? Math.Max(this.quitStart, quitTimer) : 0;
		Color tint = quitTimer > 0 ? Color.Lerp(Color.Black, Color.White, (float)quitTimer / this.quitStart) : Color.White;

		this.button.texture = this.content.Load<Texture2D>(Sprites.TitleButton.Asset);
		this.button.draw(b, tint, 0.86f + this.button.bounds.Y / 20000f);

		this.status.Draw(b, this.button.bounds, tint);
	}

	private int QuitTimer(TitleMenu title)
	{
		return this.reflection.GetField<int>(title, "quitTimer").GetValue();
	}

	// The title screen rebuilds its controller targets now and then, so this runs every tick
	private void LinkControllerNavigation(TitleMenu title)
	{
		if (title.allClickableComponents is not { } components)
		{
			return;
		}
		if (!components.Contains(this.button))
		{
			components.Add(this.button);
		}
		if (title.getComponentWithID(TitleMenu.region_newButton) is { } newGame)
		{
			LinkCorner(components, newGame);
		}
		if (this.snapWhenShown)
		{
			this.snapWhenShown = false;
			if (Game1.options.SnappyMenus)
			{
				title.setCurrentlySnappedComponentTo(ControllerId);
				title.snapCursorToCurrentSnappedComponent();
			}
		}
	}

	// Other mods put buttons in this corner too, like Generic Mod Config Menu, so they're linked into one column
	private static void LinkCorner(List<ClickableComponent> components, ClickableComponent newGame)
	{
		List<ClickableComponent> column = components
			.Where(component => component.bounds.Center.X < newGame.bounds.X && component.bounds.Center.Y > Game1.uiViewport.Height / 2)
			.OrderBy(component => component.bounds.Y)
			.ToList();
		if (column.Count == 0)
		{
			return;
		}
		for (int i = 0; i < column.Count; i++)
		{
			column[i].upNeighborID = i > 0 ? column[i - 1].myID : TitleMenu.region_muteMusic;
			column[i].downNeighborID = i < column.Count - 1 ? column[i + 1].myID : -1;
			column[i].rightNeighborID = TitleMenu.region_newButton;
		}
		newGame.leftNeighborID = column.MinBy(component => Math.Abs(component.bounds.Center.Y - newGame.bounds.Center.Y))!.myID;
	}

	// The lowest free place in the corner above the other mods' buttons
	private Rectangle Bounds()
	{
		int bottom = Game1.uiViewport.Height;
		Rectangle bounds = new(Left, bottom - 100, (int)(Sprites.TitleButton.Normal.Width * Scale), (int)(Sprites.TitleButton.Normal.Height * Scale));
		bool moved = true;
		while (moved)
		{
			moved = false;
			foreach ((Rectangle area, int gap) in this.takenAreas)
			{
				Rectangle blocked = new(area.X, bottom + area.Y - gap, area.Width, area.Height + gap);
				if (bounds.Intersects(blocked))
				{
					bounds.Y = blocked.Top - bounds.Height;
					moved = true;
				}
			}
		}
		return bounds;
	}

	/// <summary>The update status icon that sticks out of the button's top right corner.</summary>
	internal sealed class Status
	{
		private readonly ModCatalog catalog;
		private UpdateState state;
		private int revision = -1;

		public Status(ModCatalog catalog)
		{
			this.catalog = catalog;
		}

		public void Draw(SpriteBatch b, Rectangle bounds, Color tint)
		{
			if (this.catalog.Revision != this.revision)
			{
				this.state = UpdateSummary.ForAll(this.catalog.Mods);
				this.revision = this.catalog.Revision;
			}
			StatusIcons.Draw(b, this.state, new Point(bounds.Right - 8, bounds.Y - bounds.Height / 3 + StatusIcons.Size * 3 / 2), 3, tint);
		}
	}
}
