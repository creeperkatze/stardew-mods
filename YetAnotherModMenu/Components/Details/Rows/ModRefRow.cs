using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class ModRefRow : DetailRow
{
	private const int IconScale = 2;
	private const int IconGap = 8;

	private readonly string text;
	private readonly string note;
	private readonly InstalledMod? target;
	private readonly Action<InstalledMod> select;
	private readonly RowIcon? icon;

	public ModRefRow(string text, string note, InstalledMod? target, Action<InstalledMod> select, int width, RowIcon? icon = null)
	{
		int iconWidth = icon is null ? 0 : IconGap + StatusIcons.Size * IconScale;
		this.text = DrawHelper.Fit("• " + text, width - iconWidth);
		this.note = note.Length == 0 ? "" : DrawHelper.Fit("  " + note, Math.Max(0, width - iconWidth - DrawHelper.Measure(this.text)));
		this.target = target;
		this.select = select;
		this.icon = icon;
	}

	public override int Height => DrawHelper.LineHeight + 2;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		Vector2 position = new(area.X, area.Y);
		if (this.target is null)
		{
			DrawHelper.MutedText(b, this.text, position);
		}
		else
		{
			bool hovered = this.TextBounds(area).Contains(mouse);
			DrawHelper.Text(b, this.text, position, hovered ? DrawHelper.LinkHoverColor : DrawHelper.LinkColor);
		}

		int noteX = area.X + DrawHelper.Measure(this.text);
		if (this.icon is not null)
		{
			Rectangle bounds = this.IconBounds(area);
			b.Draw(Game1.content.Load<Texture2D>(Sprites.Icons.Asset), bounds, this.icon.Source, Color.White);
			noteX = bounds.Right;
		}
		DrawHelper.MutedText(b, this.note, new Vector2(noteX, area.Y));
	}

	public override bool Click(Rectangle area, Point point)
	{
		if (this.target is not null && this.TextBounds(area).Contains(point))
		{
			Game1.playSound("smallSelect");
			this.select(this.target);
			return true;
		}
		return false;
	}

	public override string? HoverText(Rectangle area, Point mouse)
	{
		return this.icon is not null && this.IconBounds(area).Contains(mouse) ? this.icon.HoverText : null;
	}

	public override IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		if (this.target is not null)
		{
			yield return this.TextBounds(area);
		}
	}

	private Rectangle TextBounds(Rectangle area)
	{
		return new Rectangle(area.X, area.Y, DrawHelper.Measure(this.text), DrawHelper.LineHeight);
	}

	private Rectangle IconBounds(Rectangle area)
	{
		int size = StatusIcons.Size * IconScale;
		return new Rectangle(area.X + DrawHelper.Measure(this.text) + IconGap, area.Y + (DrawHelper.LineHeight - size) / 2, size, size);
	}
}
