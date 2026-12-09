using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace YetAnotherModMenu.Components.Rows;

internal sealed class HeaderRow : DetailRow
{
	public const int IconSize = 96;

	private readonly Action<SpriteBatch, Rectangle> drawIcon;
	private readonly string name;
	private readonly string subtitle;
	private readonly string author;
	private readonly RowButton? button;

	public HeaderRow(Action<SpriteBatch, Rectangle> drawIcon, string name, string subtitle, string? author, int width, RowButton? button = null)
	{
		this.drawIcon = drawIcon;
		this.button = button;
		int textWidth = width - IconSize - 24 - (button is null ? 0 : DrawHelper.ButtonWidth(button.Label) + 16);
		this.name = DrawHelper.Fit(name, textWidth, Game1.dialogueFont);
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

		if (this.button is not null)
		{
			DrawHelper.Button(b, this.button.Label, this.ButtonBounds(area), mouse);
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
		return this.button is not null && this.ButtonBounds(area).Contains(mouse) ? this.button.HoverText : null;
	}

	public override IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		if (this.button is not null)
		{
			yield return this.ButtonBounds(area);
		}
	}

	private Rectangle ButtonBounds(Rectangle area)
	{
		int width = DrawHelper.ButtonWidth(this.button!.Label);
		return new Rectangle(area.Right - width, area.Y + (IconSize - DrawHelper.ButtonHeight) / 2, width, DrawHelper.ButtonHeight);
	}
}
