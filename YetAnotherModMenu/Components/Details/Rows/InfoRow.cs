using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class InfoRow : DetailRow
{
	private readonly string label;
	private readonly string value;
	private readonly int labelWidth;

	public InfoRow(string label, string value, int labelWidth)
	{
		this.label = label;
		this.value = value;
		this.labelWidth = labelWidth;
	}

	public override int Height => DrawHelper.LineHeight;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		DrawHelper.MutedText(b, this.label, new Vector2(area.X, area.Y));
		DrawHelper.Text(b, this.value, new Vector2(area.X + this.labelWidth, area.Y), DrawHelper.TextColor);
	}
}
