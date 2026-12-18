using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace TitleScreenFramework.Framework;

/// <summary>The column of buttons in the title screen's bottom left corner, laid out like the game's About and Language buttons.</summary>
internal sealed class TitleCorner
{
	public const float Scale = 3f;

	/// <summary>The space the game leaves between its buttons.</summary>
	public const int Gap = 23;

	private const int Left = 36;
	private const int FirstTop = 100;

	// Buttons higher than this would run into the top of the screen
	private const int MinTop = 8;

	// Away from the game's IDs and Generic Mod Config Menu's 509800
	private const int FirstControllerId = 4_096_210;

	private readonly IGameContentHelper content;
	private readonly IReflectionHelper reflection;
	private readonly IMonitor monitor;
	private readonly List<CornerButton> buttons = new();
	private readonly Dictionary<CornerButton, int> controllerIds = new();
	private List<CornerButton> shown = new();
	private List<(Rectangle Area, int Gap)> knownAreas = new();
	private CornerButton? pendingSnap;
	private int nextControllerId = FirstControllerId;

	// The highest quitTimer seen in the current fade, since the game doesn't expose the value it starts at
	private int quitStart;

	public TitleCorner(IGameContentHelper content, IReflectionHelper reflection, IMonitor monitor)
	{
		this.content = content;
		this.reflection = reflection;
		this.monitor = monitor;
	}

	public IReadOnlyList<CornerButton> Buttons => this.buttons;

	public IReadOnlyList<CornerButton> Shown => this.shown;

	public void SetKnownAreas(List<(Rectangle Area, int Gap)> areas)
	{
		this.knownAreas = areas;
	}

	public void Add(CornerButton button)
	{
		int index = this.buttons.FindIndex(existing => existing.Is(button.Owner, button.Id));
		if (index >= 0)
		{
			CornerButton old = this.buttons[index];
			this.buttons[index] = button;
			this.controllerIds[button] = this.controllerIds[old];
			this.controllerIds.Remove(old);
			if (this.pendingSnap == old)
			{
				this.pendingSnap = button;
			}
		}
		else
		{
			this.buttons.Add(button);
			this.controllerIds[button] = this.nextControllerId++;
			this.monitor.Log($"{button.Owner.Name} added the title screen button {button.Id}.", LogLevel.Trace);
		}
		button.Component.myID = this.controllerIds[button];
	}

	public void Remove(IManifest owner, string id)
	{
		CornerButton? button = this.buttons.Find(existing => existing.Is(owner, id));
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

	/// <summary>Whether any button is shown, so the title screen has something to redraw the cursor over.</summary>
	public bool HasShownButtons => this.shown.Count > 0;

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
		CornerButton? hit = this.shown.FirstOrDefault(button => button.Component.containsPoint(cursor.X, cursor.Y));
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
		if (title.allClickableComponents is null)
		{
			return;
		}
		foreach (CornerButton button in this.buttons)
		{
			title.allClickableComponents.Remove(button.Component);
		}
		this.shown = new();
	}

	public void Update(TitleMenu title)
	{
		this.shown = this.buttons.Where(this.IsShownNow).OrderBy(button => button.Priority).ThenBy(button => button.Owner.UniqueID, StringComparer.OrdinalIgnoreCase).ThenBy(button => button.Id, StringComparer.Ordinal).ToList();
		this.Layout(title);

		foreach (CornerButton button in this.buttons.Except(this.shown))
		{
			title.allClickableComponents?.Remove(button.Component);
		}
		this.LinkControllerNavigation(title);

		int x = Game1.getMouseX();
		int y = Game1.getMouseY();
		bool quitting = this.IsQuitting(title);
		foreach (CornerButton button in this.shown)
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

		foreach (CornerButton button in this.shown)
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

	private bool IsShownNow(CornerButton button)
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

	/// <summary>Puts every button at the lowest free place in the corner, above the other mods' buttons.</summary>
	private void Layout(TitleMenu title)
	{
		int bottom = Game1.uiViewport.Height;
		List<Rectangle> blocked = new();
		foreach ((Rectangle area, int gap) in this.knownAreas)
		{
			blocked.Add(new Rectangle(area.X, bottom + area.Y - gap, area.Width, area.Height + gap));
		}
		foreach (ClickableComponent component in this.OtherCornerComponents(title))
		{
			blocked.Add(new Rectangle(component.bounds.X, component.bounds.Y - Gap, component.bounds.Width, component.bounds.Height + Gap));
		}

		List<CornerButton> fitting = new();
		foreach (CornerButton button in this.shown)
		{
			Rectangle bounds = new(Left, bottom - FirstTop, (int)(button.Normal.Width * Scale), (int)(button.Normal.Height * Scale));
			bool moved = true;
			while (moved)
			{
				moved = false;
				foreach (Rectangle area in blocked)
				{
					if (bounds.Intersects(area))
					{
						bounds.Y = area.Top - bounds.Height;
						moved = true;
					}
				}
			}

			if (bounds.Y < MinTop)
			{
				continue;
			}
			button.Component.bounds = bounds;
			blocked.Add(new Rectangle(bounds.X, bounds.Y - Gap, bounds.Width, bounds.Height + Gap));
			fitting.Add(button);
		}
		this.shown = fitting;
	}

	/// <summary>Buttons other mods added to the title screen's list in this corner.</summary>
	private IEnumerable<ClickableComponent> OtherCornerComponents(TitleMenu title)
	{
		if (title.allClickableComponents is not { } components || title.getComponentWithID(TitleMenu.region_newButton) is not { } newGame)
		{
			return Enumerable.Empty<ClickableComponent>();
		}
		HashSet<ClickableComponent> ours = new(this.buttons.Select(button => (ClickableComponent)button.Component));
		return components.Where(component => !ours.Contains(component) && IsInCorner(component, newGame)).ToList();
	}

	private static bool IsInCorner(ClickableComponent component, ClickableComponent newGame)
	{
		return component.bounds.Center.X < newGame.bounds.X && component.bounds.Center.Y > Game1.uiViewport.Height / 2;
	}

	// The title screen rebuilds its controller targets now and then, so this runs every tick
	private void LinkControllerNavigation(TitleMenu title)
	{
		if (title.allClickableComponents is not { } components)
		{
			return;
		}
		foreach (CornerButton button in this.shown)
		{
			if (!components.Contains(button.Component))
			{
				components.Add(button.Component);
			}
		}
		if (this.shown.Count == 0)
		{
			return;
		}

		if (title.getComponentWithID(TitleMenu.region_newButton) is { } newGame)
		{
			LinkCorner(components, newGame);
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

	// Other mods put buttons in this corner too, so they're linked into one column
	private static void LinkCorner(List<ClickableComponent> components, ClickableComponent newGame)
	{
		List<ClickableComponent> column = components
			.Where(component => IsInCorner(component, newGame))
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
}
