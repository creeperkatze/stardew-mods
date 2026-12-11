using System.Collections.Generic;
using System.Linq;
using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Framework.Updates;

/// <summary>Sums up the update states of several mods.</summary>
internal static class UpdateSummary
{
	/// <summary>For every installed mod, where a few failed checks shouldn't hide that the rest are fine.</summary>
	public static UpdateState ForAll(IEnumerable<InstalledMod> mods)
	{
		List<UpdateState> states = States(mods);
		if (states.Contains(UpdateState.UpdateAvailable))
		{
			return UpdateState.UpdateAvailable;
		}
		if (states.Contains(UpdateState.Checking) || states.Contains(UpdateState.None))
		{
			return UpdateState.None;
		}
		if (states.Contains(UpdateState.UpToDate))
		{
			return UpdateState.UpToDate;
		}
		return states.Contains(UpdateState.Failed) ? UpdateState.Failed : UpdateState.None;
	}

	/// <summary>For a group, where every problem shows.</summary>
	public static UpdateState ForGroup(IEnumerable<InstalledMod> mods)
	{
		List<UpdateState> states = States(mods);
		if (states.Contains(UpdateState.UpdateAvailable))
		{
			return UpdateState.UpdateAvailable;
		}
		if (states.Contains(UpdateState.Checking) || states.Contains(UpdateState.None))
		{
			return UpdateState.None;
		}
		if (states.Contains(UpdateState.Failed))
		{
			return UpdateState.Failed;
		}
		if (states.Contains(UpdateState.UpToDate))
		{
			return UpdateState.UpToDate;
		}
		return states.Count > 0 && states.All(state => state == UpdateState.NoSources) ? UpdateState.NoSources : UpdateState.None;
	}

	private static List<UpdateState> States(IEnumerable<InstalledMod> mods)
	{
		return mods.Where(mod => mod.Kind != ModKind.Game).Select(mod => mod.Update.State).ToList();
	}
}
