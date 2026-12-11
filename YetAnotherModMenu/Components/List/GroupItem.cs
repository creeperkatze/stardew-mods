using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Components.List;

internal sealed record GroupItem(ModGroup Group, bool Expanded) : ListItem
{
	public override object Target => this.Group;
}
