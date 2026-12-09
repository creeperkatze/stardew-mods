using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Components.Rows;

internal abstract class DetailRow
{
	public abstract int Height { get; }

	public abstract void Draw(SpriteBatch b, Rectangle area, Point mouse);

	public virtual bool Click(Rectangle area, Point point)
	{
		return false;
	}

	public virtual string? HoverText(Rectangle area, Point mouse)
	{
		return null;
	}
}
