using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using StardewModdingAPI;

namespace YetAnotherModMenu.Framework.Mods;

internal sealed class ModCatalog
{
	private readonly Dictionary<string, InstalledMod> byId;
	private readonly Dictionary<InstalledMod, ModGroup> groupOf = new();
	private int revision;

	private ModCatalog(List<InstalledMod> mods)
	{
		this.Mods = mods;
		this.byId = new Dictionary<string, InstalledMod>(StringComparer.OrdinalIgnoreCase);
		foreach (InstalledMod mod in mods)
		{
			this.byId.TryAdd(mod.UniqueId, mod);
		}

		// Mods that share a top-level folder in Mods, like the parts of a mod that's split into several
		this.Groups = mods.Where(mod => TopFolder(mod) is not null)
			.GroupBy(mod => TopFolder(mod)!, StringComparer.OrdinalIgnoreCase)
			.Where(folder => folder.Count() > 1)
			.Select(folder => new ModGroup(folder.Key, folder.ToArray()))
			.ToArray();
		foreach (ModGroup group in this.Groups)
		{
			foreach (InstalledMod mod in group.Mods)
			{
				this.groupOf[mod] = group;
			}
		}
	}

	public IReadOnlyList<InstalledMod> Mods { get; }

	public IReadOnlyList<ModGroup> Groups { get; }

	public int Revision => Volatile.Read(ref this.revision);

	public static ModCatalog Build(IModRegistry registry)
	{
		List<InstalledMod> mods = new() { InstalledMod.ForGame(), InstalledMod.ForSmapi() };
		mods.AddRange(registry.GetAll().Select(InstalledMod.FromModInfo).OrderBy(mod => mod.Name, StringComparer.CurrentCultureIgnoreCase));
		return new ModCatalog(mods);
	}

	public InstalledMod? Find(string uniqueId)
	{
		return this.byId.GetValueOrDefault(uniqueId);
	}

	public ModGroup? GroupOf(InstalledMod mod)
	{
		return this.groupOf.GetValueOrDefault(mod);
	}

	public IEnumerable<InstalledMod> ContentPacksFor(InstalledMod mod)
	{
		return this.Mods.Where(pack => string.Equals(pack.ContentPackFor, mod.UniqueId, StringComparison.OrdinalIgnoreCase));
	}

	public void MarkChanged()
	{
		Interlocked.Increment(ref this.revision);
	}

	private static string? TopFolder(InstalledMod mod)
	{
		string[]? parts = mod.RelativeDirectoryPath?.Split('/', '\\');
		return parts is { Length: > 1 } ? parts[0] : null;
	}
}
