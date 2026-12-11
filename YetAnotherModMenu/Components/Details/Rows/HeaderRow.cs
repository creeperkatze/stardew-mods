using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class HeaderRow : DetailRow
{
	public const int IconSize = 96;

	private const int ButtonScale = 4;
	private const int NameIconGap = 8;

	private readonly Action<SpriteBatch, Rectangle> drawIcon;
	private readonly string name;
	private readonly string? fullName;
	private readonly RowIcon? nameIcon;
	private readonly int nameIconScale = NameIconScale();
	private readonly string subtitle;
	private readonly string author;
	private readonly RowIconButton? button;

	public HeaderRow(Action<SpriteBatch, Rectangle> drawIcon, string name, RowIcon? nameIcon, string subtitle, string? author, int width, RowIconButton? button = null)
	{
		this.drawIcon = drawIcon;
		this.nameIcon = nameIcon;
		this.button = button;
		int textWidth = width - IconSize - 24 - (button is null ? 0 : button.Source.Width * ButtonScale + 16);
		int nameIconWidth = nameIcon is null ? 0 : NameIconGap + StatusIcons.Size * this.nameIconScale;
		this.name = DrawHelper.Fit(name, textWidth - nameIconWidth, Game1.dialogueFont);
		this.fullName = this.name == name ? null : name;
		this.subtitle = DrawHelper.Fit(subtitle, textWidth);
		this.author = string.IsNullOrWhiteSpace(author) ? "" : DrawHelper.Fit(I18n.Details_Author(author), textWidth);
	}

	public override int Height => Math.Max(IconSize, Game1.dialogueFont.LineSpacing + DrawHelper.LineHeight * 2) + 8;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		this.drawIcon(b, new Rectangle(area.X, area.Y, IconSize, IconSize));

		int x = area.X + IconSize + 24;
		Utility.drawTextWithShadow(b, this.name, Game1.dialogueFont, new Vector2(x, area.Y - 4), DrawHelper.TextColor);
		int y = area.Y + Game1.dialogueFont.LineSpacing - 4;
		DrawHelper.Text(b, this.subtitle, new Vector2(x, y), DrawHelper.TextColor);
		DrawHelper.MutedText(b, this.author, new Vector2(x, y + DrawHelper.LineHeight));

		if (this.nameIcon is not null)
		{
			b.Draw(Game1.content.Load<Texture2D>(Sprites.Icons.Asset), this.NameIconBounds(area), this.nameIcon.Source, Color.White);
		}

		if (this.button is not null)
		{
			Rectangle bounds = this.ButtonBounds(area);
			b.Draw(Game1.mouseCursors2, bounds, this.button.Source, bounds.Contains(mouse) ? Color.Wheat : Color.White);
		}
	}

	public override bool Click(Rectangle area, Point point)
	{
		if (this.button is not null && this.ButtonBounds(area).Contains(point))
		{
			this.button.OnClick();
			return true;
		}
		return false;
	}

	public override string? HoverText(Rectangle area, Point mouse)
	{
		if (this.button is not null && this.ButtonBounds(area).Contains(mouse))
		{
			return this.button.HoverText;
		}
		if (this.nameIcon is not null && this.NameIconBounds(area).Contains(mouse))
		{
			return this.nameIcon.HoverText;
		}
		return this.NameBounds(area).Contains(mouse) ? this.fullName : null;
	}

	public override IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		if (this.button is not null)
		{
			yield return this.ButtonBounds(area);
		}
	}

	private Rectangle NameBounds(Rectangle area)
	{
		return new Rectangle(area.X + IconSize + 24, area.Y - 4, DrawHelper.Measure(this.name, Game1.dialogueFont), Game1.dialogueFont.LineSpacing);
	}

	// The title font is smaller in some languages like German, so the icon follows the height of its capital letters to stay 3 in English
	private static int NameIconScale()
	{
		return Game1.dialogueFont.GetGlyphs().TryGetValue('A', out SpriteFont.Glyph glyph) ? Math.Max(1, (int)Math.Round(glyph.BoundsInTexture.Height / 10f)) : 3;
	}

	private Rectangle NameIconBounds(Rectangle area)
	{
		int size = StatusIcons.Size * this.nameIconScale;
		int x = area.X + IconSize + 24 + DrawHelper.Measure(this.name, Game1.dialogueFont) + NameIconGap;
		int y = area.Y - 4 + (Game1.dialogueFont.LineSpacing - size) / 2;
		return new Rectangle(x, y, size, size);
	}

	private Rectangle ButtonBounds(Rectangle area)
	{
		int width = this.button!.Source.Width * ButtonScale;
		int height = this.button.Source.Height * ButtonScale;
		return new Rectangle(area.Right - width, area.Y, width, height);
	}
}
