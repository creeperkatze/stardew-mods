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
	private readonly object syncLock = new();
	private bool syncing;
	private bool syncAgain;
	private bool updatesChecked;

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
		this.titleButton = new TitleButton(this.Helper.GameContent, this.Helper.Reflection, this.Helper.ModRegistry, catalog);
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
			() => this.config.ShowTitleScreenButton,
			value => this.config.ShowTitleScreenButton = value,
			I18n.Config_ShowTitleButton_Name,
			I18n.Config_ShowTitleButton_Tooltip
		);
		api.AddKeybindList(
			this.ModManifest,
			() => this.config.OpenMenuKey,
			value => this.config.OpenMenuKey = value,
			I18n.Config_OpenMenuKey_Name,
			I18n.Config_OpenMenuKey_Tooltip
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
		api.AddBoolOption(
			this.ModManifest,
			() => this.config.GroupByFolder,
			value => this.config.GroupByFolder = value,
			I18n.Config_GroupByFolder_Name,
			I18n.Config_GroupByFolder_Tooltip
		);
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
		if (this.catalog is null)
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

		if (Game1.keyboardDispatcher.Subscriber is null && this.config.OpenMenuKey.JustPressed())
		{
			if (Game1.activeClickableMenu is ModsMenu menu)
			{
				if (menu.GetChildMenu() is not null)
				{
					return;
				}
				menu.Close();
			}
			else if (TitleMenu.subMenu is ModsMenu titleMenu && Game1.activeClickableMenu is TitleMenu)
			{
				titleMenu.Close();
			}
			else if (Context.IsPlayerFree || (Game1.activeClickableMenu is TitleMenu && TitleMenu.subMenu is null))
			{
				this.OpenMenu();
			}
		}
	}

	private bool ShowsTitleButton([NotNullWhen(true)] out TitleMenu? title)
	{
		title = Game1.activeClickableMenu as TitleMenu;
		return this.titleButton is not null && this.config.ShowTitleScreenButton && title is not null && TitleButton.IsVisible(title);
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
