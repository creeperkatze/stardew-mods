using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace YetAnotherModMenu.Components.Rows;

internal sealed class HeaderRow : DetailRow
{
	public const int IconSize = 96;

	private const int ButtonScale = 4;
	private const int SubtitleIconScale = 2;
	private const int SubtitleIconGap = 8;

	private readonly Action<SpriteBatch, Rectangle> drawIcon;
	private readonly string name;
	private readonly string subtitle;
	private readonly RowIcon? subtitleIcon;
	private readonly string author;
	private readonly RowIconButton? button;

	public HeaderRow(Action<SpriteBatch, Rectangle> drawIcon, string name, string subtitle, RowIcon? subtitleIcon, string? author, int width, RowIconButton? button = null)
	{
		this.drawIcon = drawIcon;
		this.subtitleIcon = subtitleIcon;
		this.button = button;
		int textWidth = width - IconSize - 24 - (button is null ? 0 : button.Source.Width * ButtonScale + 16);
		int subtitleIconWidth = subtitleIcon is null ? 0 : SubtitleIconGap + StatusIcons.Size * SubtitleIconScale;
		this.name = DrawHelper.Fit(name, textWidth, Game1.dialogueFont);
		this.subtitle = DrawHelper.Fit(subtitle, textWidth - subtitleIconWidth);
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

		if (this.subtitleIcon is not null)
		{
			b.Draw(Game1.content.Load<Texture2D>(Sprites.Icons.Asset), this.SubtitleIconBounds(area), this.subtitleIcon.Source, Color.White);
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
		return this.subtitleIcon is not null && this.SubtitleIconBounds(area).Contains(mouse) ? this.subtitleIcon.HoverText : null;
	}

	public override IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		if (this.button is not null)
		{
			yield return this.ButtonBounds(area);
		}
	}

	private Rectangle SubtitleIconBounds(Rectangle area)
	{
		int size = StatusIcons.Size * SubtitleIconScale;
		int x = area.X + IconSize + 24 + DrawHelper.Measure(this.subtitle) + SubtitleIconGap;
		int y = area.Y + Game1.dialogueFont.LineSpacing - 4 + (DrawHelper.LineHeight - size) / 2;
		return new Rectangle(x, y, size, size);
	}

	private Rectangle ButtonBounds(Rectangle area)
	{
		int width = this.button!.Source.Width * ButtonScale;
		int height = this.button.Source.Height * ButtonScale;
		return new Rectangle(area.Right - width, area.Y + (IconSize - height) / 2, width, height);
	}
}
