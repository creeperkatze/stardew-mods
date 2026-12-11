using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class ButtonsRow : DetailRow
{
	private const int Gap = 12;

	private readonly IReadOnlyList<RowButton> buttons;

	private ButtonsRow(IReadOnlyList<RowButton> buttons)
	{
		this.buttons = buttons;
	}

	public override int Height => DrawHelper.ButtonHeight + 12;

	public static IEnumerable<ButtonsRow> Flow(IEnumerable<RowButton> buttons, int width)
	{
		List<RowButton> line = new();
		int used = 0;
		foreach (RowButton original in buttons)
		{
			RowButton button = original with { Label = DrawHelper.Fit(original.Label, width - 40) };
			int buttonWidth = DrawHelper.ButtonWidth(button.Label);
			if (line.Count > 0 && used + buttonWidth > width)
			{
				yield return new ButtonsRow(line);
				line = new List<RowButton>();
				used = 0;
			}
			line.Add(button);
			used += buttonWidth + Gap;
		}
		if (line.Count > 0)
		{
			yield return new ButtonsRow(line);
		}
	}

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		foreach ((RowButton button, Rectangle bounds) in this.Layout(area))
		{
			DrawHelper.Button(b, button.Label, bounds, mouse);
		}
	}

	public override bool Click(Rectangle area, Point point)
	{
		foreach ((RowButton button, Rectangle bounds) in this.Layout(area))
		{
			if (bounds.Contains(point))
			{
				button.OnClick();
				return true;
			}
		}
		return false;
	}

	public override string? HoverText(Rectangle area, Point mouse)
	{
		foreach ((RowButton button, Rectangle bounds) in this.Layout(area))
		{
			if (bounds.Contains(mouse))
			{
				return button.HoverText;
			}
		}
		return null;
	}

	public override IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		return this.Layout(area).Select(entry => entry.Bounds);
	}

	private IEnumerable<(RowButton Button, Rectangle Bounds)> Layout(Rectangle area)
	{
		int x = area.X;
		foreach (RowButton button in this.buttons)
		{
			int width = DrawHelper.ButtonWidth(button.Label);
			yield return (button, new Rectangle(x, area.Y, width, DrawHelper.ButtonHeight));
			x += width + Gap;
		}
	}
}
