using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace YetAnotherModMenu.Components;

/// <summary>A button for Generic Mod Config Menu, which only has options with values.</summary>
internal sealed class ConfigButton
{
	private readonly Func<string> label;
	private readonly Action onClick;
	private readonly Func<bool> isBlocked;
	private Rectangle bounds;
	private int drawnAt = int.MinValue;

	public ConfigButton(Func<string> label, Action onClick, Func<bool> isBlocked)
	{
		this.label = label;
		this.onClick = onClick;
		this.isBlocked = isBlocked;
	}

	public void Draw(SpriteBatch b, Vector2 position)
	{
		string text = this.label();
		this.bounds = new Rectangle((int)position.X, (int)position.Y, DrawHelper.ButtonWidth(text), DrawHelper.ButtonHeight);
		this.drawnAt = Game1.ticks;
		DrawHelper.Button(b, text, this.bounds, MousePosition());
	}

	public bool TryClick(SButton button)
	{
		// The config menu doesn't tell when it's hidden, but then it also stops drawing the button
		bool visible = Game1.ticks <= this.drawnAt + 5;
		if (!visible || button is not (SButton.MouseLeft or SButton.ControllerA) || !this.bounds.Contains(MousePosition()) || this.isBlocked())
		{
			return false;
		}
		this.onClick();
		return true;
	}

	private static Point MousePosition()
	{
		return new Point(Game1.getMouseX(ui_scale: true), Game1.getMouseY(ui_scale: true));
	}
}
