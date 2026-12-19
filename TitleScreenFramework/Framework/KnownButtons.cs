using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;

namespace TitleScreenFramework.Framework;

/// <summary>Mods that draw their own button at a fixed place in the bottom left corner, which nothing else can find out about.</summary>
internal static class KnownButtons
{
	private const int Left = 36;
	private const int IconGap = 2;

	/// <summary>The places of the loaded mods' buttons. The Y of an area counts up from the bottom of the screen, so it is negative.</summary>
	public static List<(Rectangle Area, int Gap)> Find(IModRegistry registry)
	{
		List<(Rectangle, int)> areas = new();
		bool genericModConfigMenu = registry.IsLoaded("spacechase0.GenericModConfigMenu");
		bool modUpdateMenu = registry.IsLoaded("cat.modupdatemenu");

		if (genericModConfigMenu)
		{
			areas.Add((new Rectangle(Left, -100, 81, 75), TitleButtons.Gap));
		}
		if (modUpdateMenu)
		{
			areas.Add((new Rectangle(Left, -198, 81, 75), TitleButtons.Gap));
			// Its status icons stick out above its button
			areas.Add((new Rectangle(Left - 16, -223, 118, 48), IconGap));
		}
		if (registry.IsLoaded("Becks723.FontSettings"))
		{
			// It stacks above the two, but only counts Mod Update Menu if Generic Mod Config Menu is loaded
			int slot = !genericModConfigMenu ? 1 : modUpdateMenu ? 3 : 2;
			areas.Add((new Rectangle(Left, -99 * slot, 81, 75), TitleButtons.Gap));
		}
		if (registry.IsLoaded("Pickysaurus.NexusModsButton"))
		{
			// Same as Font Settings
			int top = !genericModConfigMenu ? 98 : modUpdateMenu ? 298 : 198;
			areas.Add((new Rectangle(Left, -top, 81, 75), TitleButtons.Gap));
		}
		if (registry.IsLoaded("GilarF.ModSettingsTab"))
		{
			// Its default place, which can be changed in its config
			areas.Add((new Rectangle(48, -198, 81, 75), TitleButtons.Gap));
		}
		return areas;
	}
}
