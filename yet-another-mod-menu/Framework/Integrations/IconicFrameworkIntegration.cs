using System;
using StardewModdingAPI;
using YetAnotherModMenu.Components;

namespace YetAnotherModMenu.Framework.Integrations;

/// <summary>Adds a button for the menu to Iconic Framework's toolbar.</summary>
internal static class IconicFrameworkIntegration
{
	private const string ModId = "furyx639.ToolbarIcons";

	// The version Iconic Framework's own integration helper asks for
	private const string MinimumVersion = "3.0.2";

	public static void TryRegister(IModRegistry registry, IMonitor monitor, Action open)
	{
		IModInfo? mod = registry.Get(ModId);
		if (mod is null)
		{
			return;
		}
		if (mod.Manifest.Version.IsOlderThan(MinimumVersion))
		{
			monitor.Log($"Iconic Framework {mod.Manifest.Version} is too old for its toolbar button, {MinimumVersion} or newer is needed.", LogLevel.Info);
			return;
		}

		try
		{
			IIconicFrameworkApi? api = registry.GetApi<IIconicFrameworkApi>(ModId);
			api?.AddToolbarIcon(Sprites.Icons.Asset, Sprites.Icons.Toolbar, I18n.Toolbar_Title, I18n.Toolbar_Description, open);
		}
		catch (Exception ex)
		{
			monitor.Log($"Couldn't add the toolbar button to Iconic Framework: {ex.Message}", LogLevel.Warn);
		}
	}
}
