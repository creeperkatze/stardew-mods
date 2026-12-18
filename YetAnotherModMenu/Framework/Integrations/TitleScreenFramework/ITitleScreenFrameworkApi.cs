using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YetAnotherModMenu.Framework.Integrations.TitleScreenFramework;

/// <summary>The part of Title Screen Framework's API this mod uses.</summary>
public interface ITitleScreenFrameworkApi
{
	void AddButton(
		string id,
		string texture,
		Rectangle normal,
		Rectangle hover,
		Action onClick,
		Action<SpriteBatch, Rectangle, Color>? drawOverlay = null,
		Func<bool>? isShown = null,
		int priority = 0
	);
}
