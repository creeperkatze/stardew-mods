using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using YetAnotherModMenu.Components;
using YetAnotherModMenu.Framework;
using YetAnotherModMenu.Framework.Icons;
using YetAnotherModMenu.Framework.Integrations.GenericModConfigMenu;
using YetAnotherModMenu.Framework.Integrations.IconicFramework;
using YetAnotherModMenu.Framework.Integrations.TitleScreenFramework;
using YetAnotherModMenu.Framework.Mods;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu;

internal sealed class ModEntry : Mod
{
	private ModConfig config = null!;
	private ModCatalog? catalog;
	private IconStore iconStore = null!;
	private ModIcons icons = null!;
	private TitleButton? titleButton;
	private GenericModConfigMenuIntegration? configMenu;
	private ConfigButton? deleteCacheButton;
	private readonly object syncLock = new();
	private bool syncing;
	private bool syncAgain;
	private bool updatesChecked;
	private volatile bool deleteCache;

	public override void Entry(IModHelper helper)
	{
		I18n.Init(helper.Translation);
		Http.Init(this.ModManifest, this.Monitor);
		this.config = helper.ReadConfig<ModConfig>();
		this.iconStore = new IconStore(Path.Combine(helper.DirectoryPath, "cache"), this.Monitor);
		this.icons = new ModIcons(this.iconStore);

		helper.Events.Content.AssetRequested += this.OnAssetRequested;
		helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
		helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
		helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
		helper.Events.Input.ButtonPressed += this.OnButtonPressed;
	}

	private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
	{
		if (e.NameWithoutLocale.IsEquivalentTo(Sprites.TitleButton.Asset))
		{
			e.LoadFromModFile<Texture2D>(Sprites.TitleButton.File, AssetLoadPriority.Exclusive);
		}
		else if (e.NameWithoutLocale.IsEquivalentTo(Sprites.Pufferchick.Asset))
		{
			e.LoadFromModFile<Texture2D>(Sprites.Pufferchick.File, AssetLoadPriority.Exclusive);
		}
		else if (e.NameWithoutLocale.IsEquivalentTo(Sprites.Icons.Asset))
		{
			e.LoadFromModFile<Texture2D>(Sprites.Icons.File, AssetLoadPriority.Exclusive);
		}
	}

	private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
	{
		ModCatalog catalog = ModCatalog.Build(this.Helper.ModRegistry);
		this.catalog = catalog;
		if (!TitleScreenFrameworkIntegration.TryRegister(this.Helper.ModRegistry, this.Monitor, catalog, this.OpenMenu))
		{
			this.titleButton = new TitleButton(this.Helper.GameContent, this.Helper.Reflection, this.Helper.ModRegistry, catalog);
		}
		this.configMenu = GenericModConfigMenuIntegration.TryCreate(this.Helper, this.Monitor);
		this.RegisterConfig();
		IconicFrameworkIntegration.TryRegister(
			this.Helper.ModRegistry,
			this.Monitor,
			() =>
			{
				if (Game1.activeClickableMenu is null)
				{
					this.OpenMenu();
				}
			}
		);

		Task.Run(() =>
			{
				this.iconStore.LoadLocal(catalog.Mods);
				if (this.config.DownloadIcons)
				{
					this.iconStore.LoadCached(catalog.Mods, this.config.PreferredIconSource);
				}
			})
			.ContinueWith(_ => this.Sync());
	}

	// Runs in the background, again if the config changes meanwhile
	private void Sync()
	{
		lock (this.syncLock)
		{
			if (this.syncing)
			{
				this.syncAgain = true;
				return;
			}
			this.syncing = true;
		}

		Task.Run(async () =>
		{
			while (true)
			{
				try
				{
					await this.SyncOnce();
				}
				catch (Exception ex)
				{
					this.Monitor.Log($"Couldn't apply the config: {ex}", LogLevel.Error);
				}

				lock (this.syncLock)
				{
					if (!this.syncAgain)
					{
						this.syncing = false;
						return;
					}
					this.syncAgain = false;
				}
			}
		});
	}

	/// <summary>Brings the update statuses and downloaded icons in line with the config.</summary>
	private async Task SyncOnce()
	{
		ModCatalog catalog = this.catalog!;
		ModConfig config = this.config;

		if (this.deleteCache)
		{
			this.deleteCache = false;
			this.iconStore.DeleteCache();
		}

		if (config.CheckForUpdates && !this.updatesChecked)
		{
			await UpdateChecker.CheckAsync(catalog, this.Monitor);
			this.updatesChecked = true;
		}
		else if (!config.CheckForUpdates)
		{
			this.updatesChecked = false;
			foreach (InstalledMod mod in catalog.Mods.Where(mod => mod.Kind != ModKind.Game))
			{
				mod.Update = UpdateCheck.Disabled;
			}
			catalog.MarkChanged();
		}

		// After the update check, which finds the pages of mods without update keys for them
		if (config.DownloadIcons)
		{
			await this.iconStore.DownloadAsync(catalog.Mods, config.PreferredIconSource);
		}
		else
		{
			this.iconStore.ClearDownloaded();
		}
	}

	private void RegisterConfig()
	{
		if (this.configMenu?.Api is not { } api)
		{
			return;
		}

		api.Register(
			this.ModManifest,
			() => this.config = new ModConfig(),
			() =>
			{
				this.Helper.WriteConfig(this.config);
				this.Sync();
			}
		);
		api.AddBoolOption(
			this.ModManifest,
			() => this.config.CheckForUpdates,
			value => this.config.CheckForUpdates = value,
			I18n.Config_CheckForUpdates_Name,
			I18n.Config_CheckForUpdates_Tooltip
		);
		api.AddBoolOption(
			this.ModManifest,
			() => this.config.GroupByFolder,
			value => this.config.GroupByFolder = value,
			I18n.Config_GroupByFolder_Name,
			I18n.Config_GroupByFolder_Tooltip
		);
		api.AddTextOption(
			this.ModManifest,
			() => this.config.DefaultFilter.ToString(),
			value => this.config.DefaultFilter = Enum.Parse<ModFilter>(value),
			I18n.Config_DefaultFilter_Name,
			I18n.Config_DefaultFilter_Tooltip,
			Enum.GetNames<ModFilter>(),
			value => ModsMenu.FilterName(Enum.Parse<ModFilter>(value))
		);
		api.AddTextOption(
			this.ModManifest,
			() => this.config.DefaultSort.ToString(),
			value => this.config.DefaultSort = Enum.Parse<ModSort>(value),
			I18n.Config_DefaultSort_Name,
			I18n.Config_DefaultSort_Tooltip,
			Enum.GetNames<ModSort>(),
			value => ModsMenu.SortName(Enum.Parse<ModSort>(value))
		);
		api.AddBoolOption(
			this.ModManifest,
			() => this.config.DownloadIcons,
			value => this.config.DownloadIcons = value,
			I18n.Config_DownloadIcons_Name,
			I18n.Config_DownloadIcons_Tooltip
		);
		api.AddTextOption(
			this.ModManifest,
			() => this.config.PreferredIconSource.ToString(),
			value => this.config.PreferredIconSource = Enum.Parse<IconSource>(value),
			I18n.Config_IconSource_Name,
			I18n.Config_IconSource_Tooltip,
			Enum.GetNames<IconSource>(),
			value => Enum.Parse<IconSource>(value) == IconSource.Nexus ? I18n.Link_Nexus() : I18n.Link_Curseforge()
		);
		this.deleteCacheButton = new ConfigButton(I18n.Config_IconCache_Delete, this.DeleteCache, () => this.configMenu.HasOpenDropdown);
		api.AddComplexOption(this.ModManifest, I18n.Config_IconCache_Name, this.deleteCacheButton.Draw, I18n.Config_IconCache_Tooltip);
	}

	private void DeleteCache()
	{
		Game1.playSound("trashcan");
		this.deleteCache = true;
		this.Sync();
	}

	private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
	{
		if (this.titleButton is null || Game1.activeClickableMenu is not TitleMenu title)
		{
			return;
		}
		if (this.ShowsTitleButton(out _))
		{
			this.titleButton.Update(title);
		}
		else
		{
			this.titleButton.Hide(title);
		}
	}

	private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
	{
		if (this.ShowsTitleButton(out TitleMenu? title))
		{
			this.titleButton!.Draw(e.SpriteBatch, title);
			title.drawMouse(e.SpriteBatch);
		}
	}

	private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
	{
		if (this.catalog is null || this.deleteCacheButton?.TryClick(e.Button) == true)
		{
			return;
		}

		if (Game1.activeClickableMenu is TitleMenu)
		{
			// The title screen keeps Escape and B for itself instead of passing them to the open menu
			if (TitleMenu.subMenu is ModsMenu open && Game1.textEntry is null && e.Button is SButton.Escape or SButton.ControllerB)
			{
				open.Back();
				this.Helper.Input.Suppress(e.Button);
				return;
			}

			Point cursor = Utility.Vector2ToPoint(e.Cursor.GetScaledScreenPixels());
			if (e.Button is SButton.MouseLeft or SButton.ControllerA && this.ShowsTitleButton(out TitleMenu? title) && !this.titleButton!.IsQuitting(title) && this.titleButton.Contains(cursor))
			{
				this.Helper.Input.Suppress(e.Button);
				this.OpenMenu();
				return;
			}
		}
	}

	private bool ShowsTitleButton([NotNullWhen(true)] out TitleMenu? title)
	{
		title = Game1.activeClickableMenu as TitleMenu;
		return this.titleButton is not null && title is not null && TitleButton.IsVisible(title);
	}

	private void OpenMenu()
	{
		ModsMenu menu = new(this.catalog!, this.icons, this.configMenu, () => this.config);
		if (Game1.activeClickableMenu is TitleMenu)
		{
			// Same sound as the title screen's about and language buttons
			Game1.playSound("newArtifact");
			TitleMenu.subMenu = menu;
			this.titleButton?.SnapWhenShown();
		}
		else
		{
			Game1.playSound("bigSelect");
			Game1.activeClickableMenu = menu;
		}
	}
}
