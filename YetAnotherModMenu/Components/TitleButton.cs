using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using YetAnotherModMenu.Framework;

namespace YetAnotherModMenu.Components;

/// <summary>A button in the title screen's bottom left corner, styled like its About and Language buttons.</summary>
internal sealed class TitleButton
{
	private const float Scale = 3f;
	private const int Left = 36;
	private const int ButtonGap = 23;
	private const int IconGap = 2;

	private readonly IGameContentHelper content;
	private readonly ModCatalog catalog;
	private readonly List<(Rectangle Area, int Gap)> takenAreas = new();
	private readonly ClickableTextureComponent button;
	private UpdateState status;
	private int statusRevision = -1;

	public TitleButton(IGameContentHelper content, IModRegistry registry, ModCatalog catalog)
	{
		this.content = content;
		this.catalog = catalog;
		this.button = new ClickableTextureComponent(Rectangle.Empty, null, Sprites.TitleButton.Normal, Scale);

		// Both mods put their buttons at fixed places in the same corner
		if (registry.IsLoaded("spacechase0.GenericModConfigMenu"))
		{
			this.takenAreas.Add((new Rectangle(Left, -100, 81, 75), ButtonGap));
		}
		if (registry.IsLoaded("cat.modupdatemenu"))
		{
			this.takenAreas.Add((new Rectangle(Left, -198, 81, 75), ButtonGap));
			// Its status icons stick out above its button
			this.takenAreas.Add((new Rectangle(Left - 16, -223, 118, 48), IconGap));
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

	public void Update()
	{
		this.button.bounds = this.Bounds();

		int x = Game1.getMouseX();
		int y = Game1.getMouseY();
		bool hovered = this.button.containsPoint(x, y);
		if (hovered && this.button.sourceRect != Sprites.TitleButton.Hover)
		{
			Game1.playSound("Cowboy_Footstep");
		}
		this.button.sourceRect = hovered ? Sprites.TitleButton.Hover : Sprites.TitleButton.Normal;
		this.button.tryHover(x, y, 0.25f);

		if (this.catalog.Revision != this.statusRevision)
		{
			this.status = UpdateSummary.ForAll(this.catalog.Mods);
			this.statusRevision = this.catalog.Revision;
		}
	}

	public void Draw(SpriteBatch b)
	{
		this.button.texture = this.content.Load<Texture2D>(Sprites.TitleButton.Asset);
		this.button.draw(b);

		// Sticks out of the top right corner
		Rectangle bounds = this.button.bounds;
		StatusIcons.Draw(b, this.status, new Point(bounds.Right - 8, bounds.Y - bounds.Height / 3 + StatusIcons.Size * 3 / 2), 3);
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
}
