using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Framework.Integrations.GenericModConfigMenu;

internal sealed class GenericModConfigMenuIntegration
{
	private const string ModId = "spacechase0.GenericModConfigMenu";
	private const string ListMenuType = "GenericModConfigMenu.Framework.ModConfigMenu";
	private const string ModMenuType = "GenericModConfigMenu.Framework.SpecificModConfigMenu";
	private const string DropdownType = "SpaceShared.UI.Dropdown";

	private readonly IMonitor monitor;
	private readonly Func<IManifest, bool>? hasConfig;
	private readonly IReflectedField<object?>? activeDropdown;
	private IClickableMenu? returnTo;

	private GenericModConfigMenuIntegration(IGenericModConfigMenuApi api, Func<IManifest, bool>? hasConfig, IReflectedField<object?>? activeDropdown, IModEvents events, IMonitor monitor)
	{
		this.Api = api;
		this.hasConfig = hasConfig;
		this.activeDropdown = activeDropdown;
		this.monitor = monitor;
		events.GameLoop.UpdateTicked += this.OnUpdateTicked;
	}

	public IGenericModConfigMenuApi Api { get; }

	/// <summary>Whether a dropdown's list is open, which covers the options below it.</summary>
	public bool HasOpenDropdown => this.activeDropdown?.GetValue() is not null;

	public static GenericModConfigMenuIntegration? TryCreate(IModHelper helper, IMonitor monitor)
	{
		IGenericModConfigMenuApi? api = helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(ModId);
		return api is null ? null : new GenericModConfigMenuIntegration(api, FindConfigLookup(helper, monitor), FindActiveDropdown(helper, monitor), helper.Events, monitor);
	}

	public bool HasConfig(InstalledMod mod)
	{
		if (mod.Manifest is null || this.hasConfig is null)
		{
			return false;
		}
		try
		{
			return this.hasConfig(mod.Manifest);
		}
		catch (Exception ex)
		{
			this.monitor.LogOnce($"Couldn't check which mods have a config menu: {ex.Message}", LogLevel.Trace);
			return false;
		}
	}

	/// <summary>Opens a mod's config menu and comes back to the given menu when it's closed.</summary>
	public void OpenConfig(InstalledMod mod, IClickableMenu returnTo)
	{
		if (Game1.activeClickableMenu is TitleMenu)
		{
			this.returnTo = returnTo;
			this.Api.OpenModMenu(mod.Manifest!);
		}
		else
		{
			this.Api.OpenModMenuAsChildMenu(mod.Manifest!);
		}
	}

	// The public API can't tell which mods registered a config menu
	private static Func<IManifest, bool>? FindConfigLookup(IModHelper helper, IMonitor monitor)
	{
		try
		{
			object api = helper.ModRegistry.GetApi(ModId)!;
			object configs = helper.Reflection.GetField<object>(api, "ConfigManager").GetValue();
			IReflectedMethod get = helper.Reflection.GetMethod(configs, "Get");
			return manifest => get.Invoke<object?>(manifest, false) is not null;
		}
		catch (Exception ex)
		{
			monitor.Log($"Couldn't find Generic Mod Config Menu's registered mods: {ex.Message}", LogLevel.Trace);
			return null;
		}
	}

	private static IReflectedField<object?>? FindActiveDropdown(IModHelper helper, IMonitor monitor)
	{
		try
		{
			Type dropdown = helper.ModRegistry.GetApi(ModId)!.GetType().Assembly.GetType(DropdownType, throwOnError: true)!;
			return helper.Reflection.GetField<object?>(dropdown, "ActiveDropdown");
		}
		catch (Exception ex)
		{
			monitor.Log($"Couldn't find Generic Mod Config Menu's open dropdown: {ex.Message}", LogLevel.Trace);
			return null;
		}
	}

	// On the title screen, closing a mod's config menu opens Generic Mod Config Menu's own mod list
	private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
	{
		if (this.returnTo is null)
		{
			return;
		}

		TitleMenu? title = Game1.activeClickableMenu as TitleMenu;
		string? shown = title is null ? null : TitleMenu.subMenu?.GetType().FullName;
		if (shown == ModMenuType)
		{
			return;
		}
		if (shown == ListMenuType)
		{
			TitleMenu.subMenu = this.returnTo;
			// Its list turns this off and only turns it back on when it closes to the title screen
			title!.titleInPosition = true;
		}
		this.returnTo = null;
	}
}
