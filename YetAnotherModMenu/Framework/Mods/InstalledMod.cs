using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI;
using StardewValley;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu.Framework.Mods;

internal sealed class InstalledMod
{
	private volatile UpdateCheck update = UpdateCheck.None;

	public InstalledMod(string uniqueId, string name, string author, string version, string description, ModKind kind)
	{
		this.UniqueId = uniqueId;
		this.Name = name;
		this.Author = author;
		this.Version = version;
		this.Description = description;
		this.Kind = kind;
	}

	public string UniqueId { get; }

	public string Name { get; }

	public string Author { get; }

	public string Version { get; }

	public string Description { get; }

	public ModKind Kind { get; }

	/// <summary>The manifest SMAPI loaded, if this is a mod.</summary>
	public IManifest? Manifest { get; init; }

	public string[] UpdateKeys { get; init; } = Array.Empty<string>();

	public string? ContentPackFor { get; init; }

	public IReadOnlyList<ModDependency> Dependencies { get; init; } = Array.Empty<ModDependency>();

	public string? MinimumApiVersion { get; init; }

	public string? DirectoryPath { get; init; }

	/// <summary>The folder path relative to the Mods folder.</summary>
	public string? RelativeDirectoryPath { get; init; }

	public IReadOnlyList<ModLink> FixedLinks { get; init; } = Array.Empty<ModLink>();

	/// <summary>When the mod was installed or last updated, in UTC.</summary>
	public DateTime Installed { get; init; }

	/// <summary>Whether this is SMAPI or one of the mods that come with it, like Console Commands.</summary>
	public bool IsPartOfSmapi => this.Kind == ModKind.Smapi || this.UniqueId.StartsWith("SMAPI.", StringComparison.OrdinalIgnoreCase);

	public UpdateCheck Update
	{
		get => this.update;
		set => this.update = value;
	}

	public static InstalledMod FromModInfo(IModInfo info)
	{
		IManifest manifest = info.Manifest;
		string? directory = ReadPath(info, "DirectoryPath");
		return new InstalledMod(
			manifest.UniqueID,
			manifest.Name,
			manifest.Author ?? "",
			manifest.Version?.ToString() ?? "",
			manifest.Description ?? "",
			info.IsContentPack ? ModKind.ContentPack : ModKind.Code
		)
		{
			Manifest = manifest,
			UpdateKeys = manifest.UpdateKeys ?? Array.Empty<string>(),
			ContentPackFor = manifest.ContentPackFor?.UniqueID,
			Dependencies = (manifest.Dependencies ?? Array.Empty<IManifestDependency>())
				.Select(dependency => new ModDependency(dependency.UniqueID, dependency.MinimumVersion?.ToString(), dependency.IsRequired))
				.ToArray(),
			MinimumApiVersion = manifest.MinimumApiVersion?.ToString(),
			DirectoryPath = directory,
			RelativeDirectoryPath = ReadPath(info, "RelativeDirectoryPath"),
			Installed = ReadInstalled(directory),
		};
	}

	public static InstalledMod ForGame()
	{
		return new InstalledMod("ConcernedApe.StardewValley", "Stardew Valley", "ConcernedApe", Game1.version, I18n.Game_Description(), ModKind.Game)
		{
			FixedLinks = new[] { new ModLink(I18n.Link_Website(), "https://www.stardewvalley.net") },
		};
	}

	public static InstalledMod ForSmapi()
	{
		return new InstalledMod("Pathoschild.SMAPI", "Stardew Modding API", "Pathoschild", Constants.ApiVersion.ToString(), I18n.Smapi_Description(), ModKind.Smapi)
		{
			UpdateKeys = new[] { "GitHub:Pathoschild/SMAPI" },
			FixedLinks = new[]
			{
				new ModLink(I18n.Link_Website(), "https://smapi.io"),
				new ModLink(I18n.Link_Nexus(), "https://www.nexusmods.com/stardewvalley/mods/2400"),
			},
		};
	}

	// IModInfo has no folder path, but the objects SMAPI's registry returns do
	private static string? ReadPath(IModInfo info, string property)
	{
		try
		{
			return info.GetType().GetProperty(property)?.GetValue(info) as string;
		}
		catch (Exception)
		{
			return null;
		}
	}

	// Unzipping keeps when a file was last changed, so when it was created tells when it was installed
	private static DateTime ReadInstalled(string? directory)
	{
		if (directory is null)
		{
			return DateTime.MinValue;
		}
		try
		{
			string manifest = Path.Combine(directory, "manifest.json");
			DateTime created = File.GetCreationTimeUtc(manifest);
			DateTime changed = File.GetLastWriteTimeUtc(manifest);
			return created > changed ? created : changed;
		}
		catch (Exception)
		{
			return DateTime.MinValue;
		}
	}
}
