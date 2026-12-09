using YetAnotherModMenu.Framework;

namespace YetAnotherModMenu.Components;

internal sealed record GroupItem(ModGroup Group, bool Expanded) : ListItem
{
	public override object Target => this.Group;
}
