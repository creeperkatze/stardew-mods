using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Components.Details.Rows;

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

	/// <summary>The clickable areas a controller can move to, from left to right.</summary>
	public virtual IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		return Enumerable.Empty<Rectangle>();
	}
}
