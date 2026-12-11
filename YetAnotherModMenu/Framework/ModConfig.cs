using StardewModdingAPI.Utilities;
using YetAnotherModMenu.Framework.Icons;

namespace YetAnotherModMenu.Framework;

internal sealed class ModConfig
{
	public bool ShowTitleScreenButton { get; set; } = true;

	public KeybindList OpenMenuKey { get; set; } = new();

	public bool CheckForUpdates { get; set; } = true;

	public bool DownloadIcons { get; set; } = true;

	public IconSource PreferredIconSource { get; set; } = IconSource.Nexus;

	public bool GroupByFolder { get; set; } = true;
}
