using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace TitleScreenFramework.Framework;

/// <summary>The buttons mods added to the title screen. Lays them out in columns in its corners, like the game's About and Language buttons.</summary>
internal sealed class TitleButtons
{
	/// <summary>The space the game leaves between its bottom buttons.</summary>
	public const int Gap = 23;

	private const int TopGap = 12;
	private const int Left = 36;
	private const int TopEdge = 16;
	private const int BottomRightEdge = 33;
	private const int BottomEdge = 25;

	// Buttons that don't fit would run into the opposite edge of the screen
	private const int MinMargin = 8;

	// Away from the game's IDs and Generic Mod Config Menu's 509800
	private const int FirstControllerId = 4_096_210;

	// Buttons of other mods are small, anything bigger is something else
	private const int MaxForeignSize = 150;

	private static readonly Region[] LayoutOrder = { Region.Custom, Region.BottomLeft, Region.BottomRight, Region.TopLeft, Region.TopRight };

	private readonly IGameContentHelper content;
	private readonly IReflectionHelper reflection;
	private readonly IMonitor monitor;
	private readonly List<TitleButton> buttons = new();
	private readonly Dictionary<TitleButton, int> controllerIds = new();

	// The game sets its buttons' neighbors once, so what this changed is put back every tick before linking again
	private readonly ConditionalWeakTable<ClickableComponent, int[]> neighborsBefore = new();

	private List<TitleButton> shown = new();
	private List<Obstacle> knownObstacles = new();
	private TitleButton? pendingSnap;
	private int nextControllerId = FirstControllerId;

	// The highest quitTimer seen in the current fade, since the game doesn't expose the value it starts at
	private int quitStart;

	private readonly record struct Obstacle(Rectangle Area, int? Gap);

	public TitleButtons(IGameContentHelper content, IReflectionHelper reflection, IMonitor monitor)
	{
		this.content = content;
		this.reflection = reflection;
		this.monitor = monitor;
	}

	public IReadOnlyList<TitleButton> Buttons => this.buttons;

	public IReadOnlyList<TitleButton> Shown => this.shown;

	/// <summary>Whether any button is shown, so the title screen has something to redraw the cursor over.</summary>
	public bool HasShownButtons => this.shown.Count > 0;

	/// <summary>Sets the places of mods that draw their own button in the bottom left corner. The Y of an area counts up from the bottom of the screen.</summary>
	public void SetKnownAreas(IEnumerable<(Rectangle Area, int Gap)> areas)
	{
		this.knownObstacles = areas.Select(area => new Obstacle(area.Area, area.Gap)).ToList();
	}

	public void Add(TitleButton button)
	{
		int index = this.buttons.FindIndex(existing => existing.Is(button.Owner, button.Id));
		if (index >= 0)
		{
			TitleButton old = this.buttons[index];
			this.buttons[index] = button;
			this.controllerIds[button] = this.controllerIds[old];
			this.controllerIds.Remove(old);
			this.shown.Remove(old);
			if (this.pendingSnap == old)
			{
				this.pendingSnap = button;
			}
			if (Game1.activeClickableMenu is TitleMenu title)
			{
				title.allClickableComponents?.Remove(old.Component);
			}
		}
		else
		{
			this.buttons.Add(button);
			this.controllerIds[button] = this.nextControllerId++;
			this.monitor.Log($"{button.Owner.Name} added the title screen button {button.Id} to {button.Region}.", LogLevel.Trace);
		}
		button.Component.myID = this.controllerIds[button];
	}

	public void Remove(IManifest owner, string id)
	{
		TitleButton? button = this.buttons.Find(existing => existing.Is(owner, id));
		if (button is null)
		{
			return;
		}
		this.buttons.Remove(button);
		this.controllerIds.Remove(button);
		this.shown.Remove(button);
		if (this.pendingSnap == button)
		{
			this.pendingSnap = null;
		}
		if (Game1.activeClickableMenu is TitleMenu title)
		{
			title.allClickableComponents?.Remove(button.Component);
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

	/// <summary>Whether the title screen is fading out to close the game, when it ignores clicks.</summary>
	public bool IsQuitting(TitleMenu title)
	{
		return this.QuitTimer(title) > 0;
	}

	/// <summary>Takes the button under the cursor and runs its action. Returns whether there was one.</summary>
	public bool TryClick(TitleMenu title, Point cursor)
	{
		if (!IsVisible(title) || this.IsQuitting(title))
		{
			return false;
		}
		TitleButton? hit = this.shown.FirstOrDefault(button => button.Component.containsPoint(cursor.X, cursor.Y));
		if (hit is null)
		{
			return false;
		}

		this.pendingSnap = hit;
		try
		{
			hit.OnClick();
		}
		catch (Exception ex)
		{
			this.monitor.Log($"The title screen button {hit} failed when clicked: {ex}", LogLevel.Error);
		}
		return true;
	}

	public void Hide(TitleMenu title)
	{
		if (title.allClickableComponents is not null)
		{
			foreach (TitleButton button in this.buttons)
			{
				title.allClickableComponents.Remove(button.Component);
			}
		}
		this.shown = new();
	}

	public void Update(TitleMenu title)
	{
		this.shown = this.buttons
			.Where(this.IsShownNow)
			.OrderBy(button => button.Priority)
			.ThenBy(button => button.Owner.UniqueID, StringComparer.OrdinalIgnoreCase)
			.ThenBy(button => button.Id, StringComparer.Ordinal)
			.ToList();
		this.Layout(title);

		foreach (TitleButton button in this.buttons.Except(this.shown))
		{
			title.allClickableComponents?.Remove(button.Component);
		}
		this.LinkControllerNavigation(title);

		int x = Game1.getMouseX();
		int y = Game1.getMouseY();
		bool quitting = this.IsQuitting(title);
		foreach (TitleButton button in this.shown)
		{
			ClickableTextureComponent component = button.Component;
			bool hovered = !quitting && component.containsPoint(x, y);
			if (hovered && component.sourceRect != button.Hover)
			{
				Game1.playSound("Cowboy_Footstep");
			}
			component.sourceRect = hovered ? button.Hover : button.Normal;
			component.tryHover(x, y, 0.25f);
		}
	}

	public void Draw(SpriteBatch b, TitleMenu title)
	{
		// The title screen fades to black over its own buttons when quitting, but this is drawn after it
		int quitTimer = this.QuitTimer(title);
		this.quitStart = quitTimer > 0 ? Math.Max(this.quitStart, quitTimer) : 0;
		Color tint = quitTimer > 0 ? Color.Lerp(Color.Black, Color.White, (float)quitTimer / this.quitStart) : Color.White;

		foreach (TitleButton button in this.shown)
		{
			if (button.Faulted)
			{
				continue;
			}
			try
			{
				ClickableTextureComponent component = button.Component;
				component.texture = this.content.Load<Texture2D>(button.Texture);
				component.draw(b, tint, 0.86f + component.bounds.Y / 20000f);
				button.DrawOverlay?.Invoke(b, component.bounds, tint);
			}
			catch (Exception ex)
			{
				button.Faulted = true;
				this.monitor.Log($"The title screen button {button} failed to draw and is hidden now: {ex}", LogLevel.Error);
			}
		}
	}

	private bool IsShownNow(TitleButton button)
	{
		if (button.Faulted)
		{
			return false;
		}
		try
		{
			return button.IsShown?.Invoke() ?? true;
		}
		catch (Exception ex)
		{
			button.Faulted = true;
			this.monitor.Log($"The title screen button {button} failed to say if it's shown and is hidden now: {ex}", LogLevel.Error);
			return false;
		}
	}

	private int QuitTimer(TitleMenu title)
	{
		return this.reflection.GetField<int>(title, "quitTimer").GetValue();
	}

	/// <summary>Puts every button at the first free place of its region, away from the game's own elements and the other mods' buttons.</summary>
	private void Layout(TitleMenu title)
	{
		Rectangle view = new(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);
		List<Obstacle> obstacles = this.FixedObstacles(title, view);
		List<TitleButton> fitting = new();

		foreach (Region region in LayoutOrder)
		{
			foreach (TitleButton button in this.shown.Where(button => button.Region == region))
			{
				Rectangle? bounds = region == Region.Custom ? this.CustomBounds(button, view) : Place(button, view, obstacles);
				if (bounds is null)
				{
					if (!button.NoRoomLogged && !button.Faulted)
					{
						button.NoRoomLogged = true;
						this.monitor.Log($"There's no room for the title screen button {button} in {button.Region}, so it's hidden.", LogLevel.Warn);
					}
					continue;
				}

				button.NoRoomLogged = false;
				button.Component.bounds = bounds.Value;
				obstacles.Add(new Obstacle(bounds.Value, region == Region.Custom ? 0 : null));
				fitting.Add(button);
			}
		}
		this.shown = fitting.OrderBy(button => this.shown.IndexOf(button)).ToList();
	}

	private Rectangle? CustomBounds(TitleButton button, Rectangle view)
	{
		try
		{
			Point position = button.GetPosition!(view);
			return new Rectangle(position, button.Size);
		}
		catch (Exception ex)
		{
			button.Faulted = true;
			this.monitor.Log($"The title screen button {button} failed to say where it is and is hidden now: {ex}", LogLevel.Error);
			return null;
		}
	}

	/// <summary>The lowest or highest free place in the button's corner, or null if there's none.</summary>
	private static Rectangle? Place(TitleButton button, Rectangle view, List<Obstacle> obstacles)
	{
		bool top = button.Region.IsTop();
		bool right = button.Region.IsRight();
		int gap = top ? TopGap : Gap;
		Point size = button.Size;

		int x = right ? view.Width - (top ? TopEdge : BottomRightEdge) - size.X : (top ? TopEdge : Left);
		int y = top ? TopEdge : view.Height - BottomEdge - size.Y;
		Rectangle bounds = new(x, y, size.X, size.Y);

		bool moved = true;
		while (moved)
		{
			moved = false;
			foreach (Obstacle obstacle in obstacles)
			{
				int space = obstacle.Gap ?? gap;
				Rectangle blocked = top
					? new Rectangle(obstacle.Area.X, obstacle.Area.Y, obstacle.Area.Width, obstacle.Area.Height + space)
					: new Rectangle(obstacle.Area.X, obstacle.Area.Y - space, obstacle.Area.Width, obstacle.Area.Height + space);
				if (bounds.Intersects(blocked))
				{
					bounds.Y = top ? blocked.Bottom : blocked.Top - bounds.Height;
					moved = true;
				}
			}
		}

		bool fits = top ? bounds.Bottom <= view.Height - MinMargin : bounds.Y >= MinMargin;
		return fits ? bounds : null;
	}

	/// <summary>Everything the buttons have to keep clear of: the game's own elements and the other mods' buttons.</summary>
	private List<Obstacle> FixedObstacles(TitleMenu title, Rectangle view)
	{
		List<Obstacle> obstacles = this.knownObstacles
			.Select(known => new Obstacle(new Rectangle(known.Area.X, view.Height + known.Area.Y, known.Area.Width, known.Area.Height), known.Gap))
			.ToList();

		HashSet<ClickableComponent> game = new();
		foreach (ClickableComponent? component in new[] { title.muteMusicButton, title.windowedButton, title.aboutButton, title.languageButton, title.backButton, title.skipButton }.Concat(title.buttons))
		{
			if (component is not null)
			{
				game.Add(component);
			}
		}
		foreach (ClickableComponent component in game.Where(component => component != title.backButton && component != title.skipButton))
		{
			obstacles.Add(new Obstacle(component.bounds, null));
		}
		if (this.Logo(title) is { } logo)
		{
			obstacles.Add(new Obstacle(logo, null));
		}

		if (title.allClickableComponents is { } components)
		{
			HashSet<ClickableComponent> ours = this.buttons.Select(button => (ClickableComponent)button.Component).ToHashSet();
			foreach (ClickableComponent component in components)
			{
				if (!ours.Contains(component) && !game.Contains(component) && component.bounds.Width <= MaxForeignSize && component.bounds.Height <= MaxForeignSize)
				{
					obstacles.Add(new Obstacle(component.bounds, null));
				}
			}
		}
		return obstacles;
	}

	/// <summary>Where the logo is, worked out from the title screen's private rectangle of its bottom left corner.</summary>
	private Rectangle? Logo(TitleMenu title)
	{
		if (this.reflection.GetField<Rectangle>(title, "cornerRect", required: false) is not { } field)
		{
			return null;
		}
		Rectangle corner = field.GetValue();
		int zoom = corner.Width / 20;
		if (zoom <= 0)
		{
			return null;
		}
		return new Rectangle(corner.X, corner.Y + 22 * zoom - 187 * zoom, 400 * zoom, 187 * zoom);
	}

	// The title screen rebuilds its controller targets now and then, so this runs every tick
	private void LinkControllerNavigation(TitleMenu title)
	{
		if (title.allClickableComponents is not { } components)
		{
			return;
		}
		foreach (TitleButton button in this.shown)
		{
			if (!components.Contains(button.Component))
			{
				components.Add(button.Component);
			}
		}
		this.RestoreNeighbors(components);

		if (this.shown.Count > 0 && title.getComponentWithID(TitleMenu.region_newButton) is { } newGame && title.getComponentWithID(TitleMenu.region_exitButton) is { } exit)
		{
			this.LinkLeftColumn(components, newGame);
			this.LinkRightColumn(components, exit);
		}

		if (this.pendingSnap is { } snapTo)
		{
			this.pendingSnap = null;
			if (Game1.options.SnappyMenus && this.shown.Contains(snapTo))
			{
				title.setCurrentlySnappedComponentTo(snapTo.Component.myID);
				title.snapCursorToCurrentSnappedComponent();
			}
		}
	}

	private void RestoreNeighbors(List<ClickableComponent> components)
	{
		foreach (ClickableComponent component in components)
		{
			if (this.neighborsBefore.TryGetValue(component, out int[]? before))
			{
				component.upNeighborID = before[0];
				component.downNeighborID = before[1];
				component.leftNeighborID = before[2];
				component.rightNeighborID = before[3];
			}
		}
	}

	private void RememberNeighbors(ClickableComponent component)
	{
		if (!this.neighborsBefore.TryGetValue(component, out _))
		{
			this.neighborsBefore.Add(component, new[] { component.upNeighborID, component.downNeighborID, component.leftNeighborID, component.rightNeighborID });
		}
	}

	private bool IsOurs(ClickableComponent component)
	{
		return this.shown.Any(button => button.Component == component);
	}

	// Everything left of the main buttons is one column, from the mute button down to the bottom left corner
	private void LinkLeftColumn(List<ClickableComponent> components, ClickableComponent newGame)
	{
		List<ClickableComponent> column = components
			.Where(component => component.bounds.Center.X < newGame.bounds.X && component.bounds.Width <= MaxForeignSize)
			.OrderBy(component => component.bounds.Y)
			.ToList();
		if (!column.Any(this.IsOurs))
		{
			return;
		}
		foreach (ClickableComponent component in column)
		{
			this.RememberNeighbors(component);
		}

		for (int i = 0; i < column.Count; i++)
		{
			if (i > 0)
			{
				column[i].upNeighborID = column[i - 1].myID;
			}
			column[i].downNeighborID = i < column.Count - 1 ? column[i + 1].myID : -1;
			if (this.IsOurs(column[i]))
			{
				column[i].rightNeighborID = TitleMenu.region_newButton;
			}
		}

		List<ClickableComponent> bottom = column.Where(component => component.bounds.Center.Y > Game1.uiViewport.Height / 2).ToList();
		if (bottom.Count > 0)
		{
			this.RememberNeighbors(newGame);
			newGame.leftNeighborID = bottom.MinBy(component => Math.Abs(component.bounds.Center.Y - newGame.bounds.Center.Y))!.myID;
		}
	}

	// Everything right of the main buttons is one column, from the windowed button down to the About button
	private void LinkRightColumn(List<ClickableComponent> components, ClickableComponent exit)
	{
		List<ClickableComponent> column = components
			.Where(component => component.bounds.Center.X > exit.bounds.Right && component.bounds.Width <= MaxForeignSize)
			.OrderBy(component => component.bounds.Y)
			.ToList();
		if (!column.Any(this.IsOurs))
		{
			return;
		}
		foreach (ClickableComponent component in column)
		{
			this.RememberNeighbors(component);
		}

		for (int i = 0; i < column.Count; i++)
		{
			if (i > 0)
			{
				column[i].upNeighborID = column[i - 1].myID;
			}
			if (i < column.Count - 1)
			{
				column[i].downNeighborID = column[i + 1].myID;
			}
			if (this.IsOurs(column[i]) && column[i].bounds.Center.Y > Game1.uiViewport.Height / 2)
			{
				column[i].leftNeighborID = TitleMenu.region_exitButton;
			}
		}
	}
}
