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
	/// <summary>Adds a button to the column in the title screen's bottom left corner, or replaces your button with the same ID.</summary>
	/// <param name="id">An ID that is unique within your mod.</param>
	/// <param name="texture">The game content asset with the button's sprites, e.g. <c>Mods/YourName.YourMod/TitleButton</c>. Load it with your mod's <c>AssetRequested</c> event.</param>
	/// <param name="normal">Where the button is in the texture. The title screen's own buttons are 27x25 pixels and are drawn at 3x.</param>
	/// <param name="hover">Where the button is in the texture while the cursor is on it.</param>
	/// <param name="onClick">Runs when the player clicks the button or presses A on it. Play the sound yourself, the game's buttons use <c>newArtifact</c>.</param>
	/// <param name="drawOverlay">Draws on top of the button, e.g. a badge. Gets the sprite batch, the button's bounds and the color to tint with, which fades to black when the game closes.</param>
	/// <param name="isShown">Whether the button is shown, checked every tick. Shown if this is null.</param>
	/// <param name="priority">Buttons with a lower number go lower in the corner. Buttons with the same number are sorted by mod.</param>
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

	/// <summary>Removes one of your buttons.</summary>
	void RemoveButton(string id);
}
