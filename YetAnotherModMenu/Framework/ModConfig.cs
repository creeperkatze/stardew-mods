using YetAnotherModMenu.Components;
using YetAnotherModMenu.Framework.Icons;

namespace YetAnotherModMenu.Framework;

internal sealed class ModConfig
{
	public bool CheckForUpdates { get; set; } = true;

	public bool DownloadIcons { get; set; } = true;

	public IconSource PreferredIconSource { get; set; } = IconSource.Nexus;

	public bool GroupByFolder { get; set; } = true;

	public ModFilter DefaultFilter { get; set; } = ModFilter.All;

	public ModSort DefaultSort { get; set; } = ModSort.Name;
}
