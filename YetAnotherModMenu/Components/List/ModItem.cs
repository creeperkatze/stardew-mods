using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Components.List;

internal sealed record ModItem(InstalledMod Mod, TreeLine Tree) : ListItem
{
	public override object Target => this.Mod;
}
