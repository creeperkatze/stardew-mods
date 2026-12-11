using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class HeadingRow : DetailRow
{
	private readonly string text;

	public HeadingRow(string text)
	{
		this.text = text;
	}

	public override int Height => 20 + DrawHelper.LineHeight + 12;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		DrawHelper.BoldText(b, this.text, new Vector2(area.X, area.Y + 20), DrawHelper.TextColor);
		b.Draw(Game1.staminaRect, new Rectangle(area.X, area.Y + 20 + DrawHelper.LineHeight + 2, area.Width, 2), DrawHelper.MutedColor * 0.5f);
	}
}
