using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class StatusRow : DetailRow
{
	private const int BoxHeight = 64;
	private const int IconSlot = 40;

	private readonly UpdateState state;
	private readonly string text;
	private readonly Color? tint;
	private readonly RowButton? button;
	private readonly int textOffset;

	public StatusRow(UpdateState state, string text, int width, Color? tint = null, RowButton? button = null)
	{
		this.state = state;
		this.tint = tint;
		this.button = button;
		this.textOffset = StatusIcons.Has(state) ? IconSlot : 0;
		int buttonWidth = button is null ? 0 : DrawHelper.ButtonWidth(button.Label) + 16;
		this.text = DrawHelper.Fit(text, width - buttonWidth - this.textOffset - (tint is null ? 0 : 40));
	}

	public override int Height => this.tint is null ? Math.Max(DrawHelper.LineHeight, StatusIcons.Size * 2) : BoxHeight;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		if (this.tint is not { } tint)
		{
			StatusIcons.Draw(b, this.state, new Point(area.X + IconSlot / 2 - 4, area.Center.Y), 2);
			DrawHelper.MutedText(b, this.text, new Vector2(area.X + this.textOffset, area.Center.Y - DrawHelper.LineHeight / 2));
			return;
		}

		Rectangle box = new(area.X, area.Y, area.Width, BoxHeight);
		DrawHelper.Box(b, Sprites.Cursors.PlainBox, box, tint);
		StatusIcons.Draw(b, this.state, new Point(box.X + 16 + IconSlot / 2 - 4, box.Center.Y), 2);
		DrawHelper.Text(b, this.text, new Vector2(box.X + 20 + this.textOffset, box.Y + (BoxHeight - DrawHelper.LineHeight) / 2 + 2), DrawHelper.TextColor);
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
		return new Rectangle(area.Right - width - 8, area.Y + (BoxHeight - DrawHelper.ButtonHeight) / 2, width, DrawHelper.ButtonHeight);
	}
}
