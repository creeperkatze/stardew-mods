using YetAnotherModMenu.Framework;

namespace YetAnotherModMenu.Components;

internal sealed record ModItem(InstalledMod Mod, TreeLine Tree) : ListItem
{
	public override object Target => this.Mod;
}
