using System;
using StardewModdingAPI;
using YetAnotherModMenu.Components;
using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Framework.Integrations.TitleScreenFramework;

/// <summary>Puts the title screen button in Title Screen Framework's corner, so it doesn't overlap the buttons of other mods.</summary>
internal static class TitleScreenFrameworkIntegration
{
	private const string ModId = "Creeperkatze.TitleScreenFramework";

	/// <summary>Returns whether the framework has the button now, or else the mod has to draw it itself.</summary>
	public static bool TryRegister(IModRegistry registry, IMonitor monitor, ModCatalog catalog, Action open)
	{
		if (!registry.IsLoaded(ModId))
		{
			return false;
		}

		try
		{
			if (registry.GetApi<ITitleScreenFrameworkApi>(ModId) is not { } api)
			{
				return false;
			}
			TitleButton.Status status = new(catalog);
			api.AddButton("Menu", Sprites.TitleButton.Asset, Sprites.TitleButton.Normal, Sprites.TitleButton.Hover, open, status.Draw);
			return true;
		}
		catch (Exception ex)
		{
			monitor.Log($"Couldn't add the title screen button to Title Screen Framework: {ex.Message}", LogLevel.Warn);
			return false;
		}
	}
}
