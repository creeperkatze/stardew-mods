using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class SpacerRow : DetailRow
{
	private readonly int height;

	public SpacerRow(int height)
	{
		this.height = height;
	}

	public override int Height => this.height;

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse) { }
}
