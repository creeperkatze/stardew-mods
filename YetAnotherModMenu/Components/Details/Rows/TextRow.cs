using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class TextRow : DetailRow
{
	private readonly string text;
	private readonly bool muted;

	public TextRow(string text, bool muted = false)
	{
		this.text = text;
		this.muted = muted;
	}

	public override int Height => DrawHelper.LineHeight;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		if (this.muted)
		{
			DrawHelper.MutedText(b, this.text, new Vector2(area.X, area.Y));
		}
		else
		{
			DrawHelper.Text(b, this.text, new Vector2(area.X, area.Y), DrawHelper.TextColor);
		}
	}
}
