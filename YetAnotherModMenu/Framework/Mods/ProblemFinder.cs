using System.Collections.Generic;
using StardewModdingAPI;

namespace YetAnotherModMenu.Framework.Mods;

/// <summary>Finds what's wrong with a mod's setup.</summary>
internal static class ProblemFinder
{
	public static IReadOnlyList<string> Find(InstalledMod mod, ModCatalog catalog)
	{
		List<string> problems = new();

		if (mod.ContentPackFor is { } framework && catalog.Find(framework) is null)
		{
			problems.Add(I18n.Problem_MissingFramework(framework));
		}

		foreach (ModDependency dependency in mod.Dependencies)
		{
			InstalledMod? installed = catalog.Find(dependency.UniqueId);
			if (installed is null)
			{
				if (dependency.IsRequired)
				{
					problems.Add(I18n.Problem_MissingDependency(dependency.UniqueId));
				}
			}
			else if (dependency.MinimumVersion is { } minimum && IsOlder(installed.Version, minimum))
			{
				problems.Add(I18n.Problem_OutdatedDependency(installed.Name, minimum, installed.Version));
			}
		}

		foreach (string error in mod.Update.Errors)
		{
			problems.Add(I18n.Problem_UpdateCheck(error));
		}
		return problems;
	}

	private static bool IsOlder(string version, string minimum)
	{
		return SemanticVersion.TryParse(version, out ISemanticVersion? parsed)
			&& SemanticVersion.TryParse(minimum, out ISemanticVersion? parsedMinimum)
			&& parsed.IsOlderThan(parsedMinimum);
	}
}
