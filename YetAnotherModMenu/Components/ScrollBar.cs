using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace YetAnotherModMenu.Components;

internal sealed class ScrollBar
{
	public const int Width = 44;

	private Rectangle up;
	private Rectangle down;
	private Rectangle track;
	private bool dragging;
	private int offset;

	public int Total { get; set; }

	public int Visible { get; set; }

	public int MaxOffset => Math.Max(0, this.Total - this.Visible);

	public int Offset
	{
		get => this.offset;
		set => this.offset = Math.Clamp(value, 0, this.MaxOffset);
	}

	public bool IsNeeded => this.MaxOffset > 0;

	private Rectangle Thumb
	{
		get
		{
			int height = Sprites.Cursors.ScrollThumb.Height * 4;
			int y = this.track.Y + (this.MaxOffset == 0 ? 0 : (this.track.Height - height) * this.Offset / this.MaxOffset);
			return new Rectangle(this.track.X, y, this.track.Width, height);
		}
	}

	public void SetBounds(Rectangle area)
	{
		this.up = new Rectangle(area.X, area.Y, Width, 48);
		this.down = new Rectangle(area.X, area.Bottom - 48, Width, 48);
		this.track = new Rectangle(area.X + 10, this.up.Bottom + 4, 24, Math.Max(0, this.down.Y - this.up.Bottom - 8));
		this.Offset = this.offset;
	}

	public bool Click(Point point, int step)
	{
		if (!this.IsNeeded)
		{
			return false;
		}

		int before = this.Offset;
		if (this.up.Contains(point))
		{
			this.Offset -= step;
		}
		else if (this.down.Contains(point))
		{
			this.Offset += step;
		}
		else if (this.Thumb.Contains(point))
		{
			this.dragging = true;
			return true;
		}
		else if (this.track.Contains(point))
		{
			this.Offset += point.Y < this.Thumb.Y ? -this.Visible : this.Visible;
		}
		else
		{
			return false;
		}

		if (this.Offset != before)
		{
			Game1.playSound("shwip");
		}
		return true;
	}

	public void Drag(int y)
	{
		if (!this.dragging)
		{
			return;
		}

		Rectangle thumb = this.Thumb;
		float range = Math.Max(1, this.track.Height - thumb.Height);
		this.Offset = (int)Math.Round((y - this.track.Y - thumb.Height / 2f) / range * this.MaxOffset);
	}

	public void Release()
	{
		this.dragging = false;
	}

	public void Draw(SpriteBatch b)
	{
		if (!this.IsNeeded)
		{
			return;
		}

		b.Draw(Game1.mouseCursors, new Vector2(this.up.X, this.up.Y), Sprites.Cursors.ScrollUp, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
		b.Draw(Game1.mouseCursors, new Vector2(this.down.X, this.down.Y), Sprites.Cursors.ScrollDown, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
		DrawHelper.Box(b, Sprites.Cursors.ScrollTrack, this.track, Color.White);
		// The sprite isn't square, so it's drawn whole like the game's scroll bars
		Rectangle thumb = this.Thumb;
		b.Draw(Game1.mouseCursors, new Vector2(thumb.X, thumb.Y), Sprites.Cursors.ScrollThumb, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 1f);
	}
}
