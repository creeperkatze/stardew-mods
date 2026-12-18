# Title Screen Framework

Lets mods add buttons to the title screen without overlapping each other.

Mods like Generic Mod Config Menu, Font Settings and Nexus Mods Button each draw a button in the bottom left corner at a place they guessed. Add a button the same way and it ends up on top of one of them. This mod owns that corner instead. Mods ask for a button, and it stacks them above everything else there.

- Stacks buttons above the ones of Generic Mod Config Menu, Mod Update Menu, Font Settings, Nexus Mods Button and Mod Settings Tab, and above any other button that is in the title screen's list of clickable components.
- Draws the buttons like the game's About and Language buttons, with the same hover sound and fade when the game closes.
- Links the buttons into the controller navigation and moves the controller back onto a button when its menu closes.
- A button that throws an error is logged and hidden, it can't break the title screen.

Players don't see anything of it until another mod uses it.

## For mod authors

1. Add `Creeperkatze.TitleScreenFramework` to your manifest's `Dependencies` with `"IsRequired": false`, or `true` if you don't draw the button yourself without it.
2. Copy [ITitleScreenFrameworkApi.cs](Api/ITitleScreenFrameworkApi.cs) into your mod and change its namespace.
3. Get the API once the game has launched and add your button:

```cs
private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
{
	ITitleScreenFrameworkApi? api = this.Helper.ModRegistry.GetApi<ITitleScreenFrameworkApi>("Creeperkatze.TitleScreenFramework");
	if (api is null)
	{
		return; // draw your own button
	}

	api.AddButton(
		id: "Menu",
		texture: "Mods/YourName.YourMod/TitleButton",
		normal: new Rectangle(0, 0, 27, 25),
		hover: new Rectangle(27, 0, 27, 25),
		onClick: this.OpenMenu
	);
}
```

The texture is a game content asset, so provide it in your mod's `AssetRequested` event. Draw it like the title screen's own buttons: 27x25 pixels, shown at 3x, with one sprite for the idle and one for the hovered button.

`AddButton` also takes:

| Parameter     | What it does                                                                                     |
| ------------- | ------------------------------------------------------------------------------------------------ |
| `drawOverlay` | Draws on top of the button, e.g. a badge. Gets the sprite batch, the button's bounds and a tint. |
| `isShown`     | Hides the button when it returns `false`. It's checked every tick.                               |
| `priority`    | A button with a lower number goes lower in the corner. Ties are sorted by mod.                   |

Use `RemoveButton(id)` to take a button away again. Adding a button with an ID you used before replaces it.

The framework doesn't play a sound when a button is clicked. Play `newArtifact` like the game's About and Language buttons do.

## Development

Run `title_buttons` in the SMAPI console to see every button mods added and where it is.
