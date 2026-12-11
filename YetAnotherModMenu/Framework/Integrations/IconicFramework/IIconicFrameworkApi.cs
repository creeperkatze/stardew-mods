using System;
using Microsoft.Xna.Framework;

namespace YetAnotherModMenu.Framework.Integrations.IconicFramework;

/// <summary>The part of Iconic Framework's API this mod uses.</summary>
public interface IIconicFrameworkApi
{
	void AddToolbarIcon(string texturePath, Rectangle? sourceRect, Func<string>? getTitle, Func<string>? getDescription, Action onClick, Action? onRightClick = null);
}
