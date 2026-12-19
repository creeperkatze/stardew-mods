using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TitleScreenFramework.Api;

/// <summary>
/// The API of Title Screen Framework. Copy this file into your mod and get it with
/// <c>helper.ModRegistry.GetApi&lt;ITitleScreenFrameworkApi&gt;("Creeperkatze.TitleScreenFramework")</c> once the game has launched.
/// </summary>
public interface ITitleScreenFrameworkApi
{
	/// <summary>Adds a button to the title screen, or replaces your button with the same ID.</summary>
	/// <param name="id">An ID that is unique within your mod.</param>
	/// <param name="texture">The game content asset with the button's sprites, e.g. <c>Mods/YourName.YourMod/TitleButton</c>. Load it with your mod's <c>AssetRequested</c> event.</param>
	/// <param name="normal">Where the button is in the texture.</param>
	/// <param name="hover">Where the button is in the texture while the cursor is on it.</param>
	/// <param name="onClick">Runs when the player clicks the button or presses A on it. Play the sound yourself, the game's buttons use <c>newArtifact</c>.</param>
	/// <param name="drawOverlay">Draws on top of the button, e.g. a badge. Gets the sprite batch, the button's bounds and the color to tint with, which fades to black when the game closes.</param>
	/// <param name="isShown">Whether the button is shown, checked every tick. Shown if this is null.</param>
	/// <param name="priority">Buttons with a lower number go closer to the corner. Buttons with the same number are sorted by mod.</param>
	/// <param name="region">Where the button goes, one of the <see cref="TitleScreenRegions"/>. The bottom left corner if this is null.</param>
	/// <param name="scale">How much bigger than its sprite the button is drawn. 3 in the bottom corners, like the About button, and 4 in the top corners, like the mute button, if this is 0.</param>
	/// <param name="getPosition">For the <see cref="TitleScreenRegions.Custom"/> region: gets the button's top left corner from the bounds of the screen, checked every tick.</param>
	void AddButton(
		string id,
		string texture,
		Rectangle normal,
		Rectangle hover,
		Action onClick,
		Action<SpriteBatch, Rectangle, Color>? drawOverlay = null,
		Func<bool>? isShown = null,
		int priority = 0,
		string? region = null,
		float scale = 0,
		Func<Rectangle, Point>? getPosition = null
	);

	/// <summary>Removes one of your buttons.</summary>
	void RemoveButton(string id);
}

/// <summary>The places on the title screen a button can go. Buttons in a region are stacked, and kept clear of the game's elements and of other mods' buttons.</summary>
public static class TitleScreenRegions
{
	/// <summary>Stacked upwards in the bottom left corner, above the buttons of Generic Mod Config Menu and others.</summary>
	public const string BottomLeft = "BottomLeft";

	/// <summary>Stacked upwards in the bottom right corner, above the game's Language button.</summary>
	public const string BottomRight = "BottomRight";

	/// <summary>Stacked downwards in the top left corner, below the game's mute button.</summary>
	public const string TopLeft = "TopLeft";

	/// <summary>Stacked downwards in the top right corner, below the game's windowed button.</summary>
	public const string TopRight = "TopRight";

	/// <summary>Anywhere you say. The button isn't moved, but other buttons keep clear of it.</summary>
	public const string Custom = "Custom";
}
