using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using YetAnotherModMenu.Framework.Updates.WebApi;

namespace YetAnotherModMenu.Framework.Mods;

internal static class LinkResolver
{
	private static readonly Regex GitHubRepo = new(@"^[\w.-]+/[\w.-]+$");

	private enum Site
	{
		Nexus,
		CurseForge,
		ModDrop,
		GitHub,
		Website,
		Source,
		Fixed,
		Unofficial,
	}

	public static IReadOnlyList<ModLink> GetLinks(InstalledMod mod)
	{
		List<(Site Site, ModLink Link)> links = new();
		HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

		void Add(Site site, string label, string? url)
		{
			if (!string.IsNullOrWhiteSpace(url) && seen.Add(url.TrimEnd('/')))
			{
				links.Add((site, new ModLink(label, url)));
			}
		}

		foreach (string key in mod.UpdateKeys)
		{
			if (TryParseKey(key, out string site, out string id))
			{
				switch (site)
				{
					case "nexus":
						Add(Site.Nexus, I18n.Link_Nexus(), NexusUrl(id));
						break;
					case "curseforge":
						Add(Site.CurseForge, I18n.Link_Curseforge(), CurseForgeUrl(id));
						break;
					case "moddrop":
						Add(Site.ModDrop, I18n.Link_Moddrop(), ModDropUrl(id));
						break;
					case "github":
						Add(Site.GitHub, I18n.Link_Github(), GitHubUrl(id));
						break;
				}
			}
		}

		ApiMetadata? metadata = mod.Update.Metadata;
		if (metadata is not null)
		{
			Add(Site.Nexus, I18n.Link_Nexus(), NexusUrl(metadata.NexusId?.ToString()));
			Add(Site.CurseForge, I18n.Link_Curseforge(), CurseForgeUrl(metadata.CurseForgeId?.ToString()));
			Add(Site.ModDrop, I18n.Link_Moddrop(), ModDropUrl(metadata.ModDropId?.ToString()));
			Add(Site.GitHub, I18n.Link_Github(), GitHubUrl(metadata.GitHubRepo));
			Add(Site.Website, I18n.Link_Website(), metadata.CustomUrl);
			Add(Site.Source, I18n.Link_Source(), metadata.CustomSourceUrl);
			if (metadata.Unofficial?.Version is { } unofficial)
			{
				Add(Site.Unofficial, I18n.Link_Unofficial(unofficial), metadata.Unofficial.Url);
			}
		}

		foreach (ModLink link in mod.FixedLinks)
		{
			Add(Site.Fixed, link.Label, link.Url);
		}

		return links.OrderBy(link => link.Site).Select(link => link.Link).ToArray();
	}

	public static int? NexusId(InstalledMod mod)
	{
		return SiteId(mod, "nexus", mod.Update.Metadata?.NexusId);
	}

	public static int? CurseForgeId(InstalledMod mod)
	{
		return SiteId(mod, "curseforge", mod.Update.Metadata?.CurseForgeId);
	}

	// Update keys come first since the mod's author wrote them
	private static int? SiteId(InstalledMod mod, string site, int? fromMetadata)
	{
		foreach (string key in mod.UpdateKeys)
		{
			if (TryParseKey(key, out string keySite, out string id) && keySite == site && PositiveId(id) is { } value)
			{
				return value;
			}
		}
		return fromMetadata is > 0 ? fromMetadata : null;
	}

	private static bool TryParseKey(string key, out string site, out string id)
	{
		string trimmed = key.Trim();
		int subkey = trimmed.IndexOf('@');
		if (subkey >= 0)
		{
			trimmed = trimmed[..subkey];
		}

		int colon = trimmed.IndexOf(':');
		if (colon <= 0)
		{
			site = id = "";
			return false;
		}
		site = trimmed[..colon].Trim().ToLowerInvariant();
		id = trimmed[(colon + 1)..].Trim();
		return id.Length > 0;
	}

	private static string? NexusUrl(string? id)
	{
		return PositiveId(id) is { } value ? $"https://www.nexusmods.com/stardewvalley/mods/{value}" : null;
	}

	private static string? CurseForgeUrl(string? id)
	{
		return PositiveId(id) is { } value ? $"https://www.curseforge.com/projects/{value}" : null;
	}

	private static string? ModDropUrl(string? id)
	{
		return PositiveId(id) is { } value ? $"https://www.moddrop.com/stardew-valley/mods/{value}" : null;
	}

	private static string? GitHubUrl(string? repo)
	{
		return repo is not null && GitHubRepo.IsMatch(repo) ? $"https://github.com/{repo}" : null;
	}

	private static int? PositiveId(string? id)
	{
		return int.TryParse(id, out int value) && value > 0 ? value : null;
	}
}
