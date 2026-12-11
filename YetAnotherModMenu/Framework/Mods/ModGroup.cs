using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace YetAnotherModMenu.Framework.Mods;

/// <summary>Mods in the same folder, shown together in the list.</summary>
internal sealed class ModGroup
{
	// Tags like "[A_TK] - " in front of folder names
	private static readonly Regex LeadingTags = new(@"^(\[[^\]]*\]\s*-?\s*)+");

	public ModGroup(string folder, IReadOnlyList<InstalledMod> mods)
	{
		string name = LeadingTags.Replace(folder, "").Trim();
		this.Name = name.Length > 0 ? name : folder;
		this.Mods = mods;
	}

	public string Name { get; }

	public IReadOnlyList<InstalledMod> Mods { get; }
}
