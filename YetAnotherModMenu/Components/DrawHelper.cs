using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace YetAnotherModMenu.Components;

internal static class DrawHelper
{
	public const int ButtonHeight = 48;

	public static readonly Color HoverTint = Color.Lerp(Color.White, Color.Wheat, 0.5f);
	public static readonly Color UpdateTint = new(180, 225, 140);
	public static readonly Color LinkColor = new(40, 90, 170);
	public static readonly Color LinkHoverColor = new(70, 130, 220);

	public static Color TextColor => Game1.textColor;

	public static Color MutedColor => Game1.textColor * 0.6f;

	public static int LineHeight => Game1.smallFont.LineSpacing;

	public static void Box(SpriteBatch b, Rectangle sprite, Rectangle area, Color color)
	{
		IClickableMenu.drawTextureBox(b, Game1.mouseCursors, sprite, area.X, area.Y, area.Width, area.Height, color, 4f, drawShadow: false);
	}

	public static void Text(SpriteBatch b, string text, Vector2 position, Color color)
	{
		Utility.drawTextWithShadow(b, text, Game1.smallFont, position, color);
	}

	public static void MutedText(SpriteBatch b, string text, Vector2 position)
	{
		b.DrawString(Game1.smallFont, text, position, MutedColor);
	}

	public static void BoldText(SpriteBatch b, string text, Vector2 position, Color color)
	{
		Utility.drawBoldText(b, text, Game1.smallFont, position, color);
	}

	public static int Measure(string text, SpriteFont? font = null)
	{
		return (int)Math.Ceiling((font ?? Game1.smallFont).MeasureString(text).X);
	}

	public static string Fit(string text, int width, SpriteFont? font = null)
	{
		font ??= Game1.smallFont;
		if (font.MeasureString(text).X <= width)
		{
			return text;
		}

		const string ellipsis = "…";
		int length = text.Length;
		while (length > 0 && font.MeasureString(text[..length] + ellipsis).X > width)
		{
			length--;
		}
		return text[..length].TrimEnd() + ellipsis;
	}

	// Unlike Game1.parseText, this also breaks long words like links
	public static IEnumerable<string> Wrap(string text, int width)
	{
		foreach (string paragraph in text.Replace("\r", "").Split('\n'))
		{
			string line = "";
			foreach (string word in paragraph.Split(' '))
			{
				string candidate = line.Length == 0 ? word : $"{line} {word}";
				if (Measure(candidate) <= width)
				{
					line = candidate;
					continue;
				}
				if (line.Length > 0)
				{
					yield return line;
				}
				line = word;
				while (line.Length > 1 && Measure(line) > width)
				{
					int length = FitLength(line, width);
					yield return line[..length];
					line = line[length..];
				}
			}
			yield return line;
		}
	}

	public static int ButtonWidth(string label)
	{
		return Measure(label) + 40;
	}

	public static void Button(SpriteBatch b, string label, Rectangle area, Point mouse)
	{
		Box(b, Sprites.Cursors.Button, area, area.Contains(mouse) ? Color.Wheat : Color.White);
		Vector2 size = Game1.smallFont.MeasureString(label);
		Text(b, label, new Vector2(area.X + (area.Width - size.X) / 2, area.Y + (area.Height - size.Y) / 2 + 2), TextColor);
	}

	public static int FitLength(string text, int width)
	{
		int length = 1;
		while (length < text.Length && Measure(text[..(length + 1)]) <= width)
		{
			length++;
		}
		return length;
	}
}
