using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using SkiaSharp;
using StardewModdingAPI;

namespace YetAnotherModMenu.Framework;

/// <summary>Loads each mod's icon.png, or the thumbnail of its Nexus or CurseForge page if it has none.</summary>
internal sealed class IconStore
{
	public static readonly int[] Sizes = { 56, 88 };

	private const string NexusGraphQl = "https://api.nexusmods.com/v2/graphql";

	// CurseForge's own API needs a key, CFWidget shares its project data without one
	private const string CurseForgeWidget = "https://api.cfwidget.com/";
	private const int NexusBatchSize = 50;

	private readonly ConcurrentDictionary<string, Dictionary<int, Color[]>> icons = new(StringComparer.OrdinalIgnoreCase);
	private readonly ConcurrentDictionary<string, bool> local = new(StringComparer.OrdinalIgnoreCase);
	private readonly ConcurrentDictionary<string, (IconSource Site, int Id)> downloadedFrom = new(StringComparer.OrdinalIgnoreCase);
	private readonly string cacheFolder;
	private readonly IMonitor monitor;

	public IconStore(string cacheFolder, IMonitor monitor)
	{
		this.cacheFolder = cacheFolder;
		this.monitor = monitor;
	}

	public Color[]? Get(string modId, int size)
	{
		return this.icons.TryGetValue(modId, out Dictionary<int, Color[]>? sizes) ? sizes.GetValueOrDefault(size) : null;
	}

	public void LoadLocal(IEnumerable<InstalledMod> mods)
	{
		foreach (InstalledMod mod in mods)
		{
			string? path = mod.DirectoryPath is null ? null : Path.Combine(mod.DirectoryPath, "icon.png");
			if (path is not null && File.Exists(path) && this.Add(mod.UniqueId, path))
			{
				this.local[mod.UniqueId] = true;
			}
		}
	}

	public async Task DownloadAsync(IEnumerable<InstalledMod> mods, IconSource preferred)
	{
		// Mods that already show the thumbnail of the right page are skipped
		Dictionary<(IconSource Site, int Id), List<InstalledMod>> bySource = mods.Where(mod => mod.Kind != ModKind.Game && !this.local.ContainsKey(mod.UniqueId))
			.Select(mod => (Mod: mod, Source: PickSource(mod, preferred)))
			.Where(entry => entry.Source is not null && !(this.downloadedFrom.TryGetValue(entry.Mod.UniqueId, out (IconSource Site, int Id) current) && current == entry.Source))
			.GroupBy(entry => entry.Source!.Value)
			.ToDictionary(group => group.Key, group => group.Select(entry => entry.Mod).ToList());
		if (bySource.Count == 0)
		{
			return;
		}

		Directory.CreateDirectory(this.cacheFolder);
		Dictionary<int, string> nexusThumbnails = new();
		try
		{
			int[] nexusIds = bySource.Keys.Where(source => source.Site == IconSource.Nexus).Select(source => source.Id).ToArray();
			foreach (int[] batch in nexusIds.Chunk(NexusBatchSize))
			{
				foreach ((int id, string url) in await QueryNexusThumbnails(batch))
				{
					nexusThumbnails[id] = url;
				}
			}
		}
		catch (Exception ex)
		{
			this.monitor.Log($"Couldn't look up mod icons on Nexus, using cached ones: {ex.Message}", LogLevel.Trace);
		}

		using SemaphoreSlim downloads = new(4);
		await Task.WhenAll(
			bySource.Select(async entry =>
			{
				(IconSource site, int id) = entry.Key;
				await downloads.WaitAsync();
				try
				{
					string? url = site == IconSource.Nexus ? nexusThumbnails.GetValueOrDefault(id) : await this.QueryCurseForgeThumbnail(id);
					if (await this.GetCachedFile(site, id, url) is { } file)
					{
						foreach (InstalledMod mod in entry.Value)
						{
							if (this.Add(mod.UniqueId, file))
							{
								this.downloadedFrom[mod.UniqueId] = entry.Key;
							}
						}
					}
				}
				catch (Exception ex)
				{
					this.monitor.Log($"Couldn't download the icon for {site} mod {id}: {ex.Message}", LogLevel.Trace);
				}
				finally
				{
					downloads.Release();
				}
			})
		);
	}

	/// <summary>Forgets the downloaded thumbnails and keeps the mods' own icon.png files.</summary>
	public void ClearDownloaded()
	{
		foreach (string modId in this.downloadedFrom.Keys)
		{
			this.icons.TryRemove(modId, out _);
		}
		this.downloadedFrom.Clear();
	}

	// The preferred site if the mod is on it, otherwise the other one
	private static (IconSource Site, int Id)? PickSource(InstalledMod mod, IconSource preferred)
	{
		int? nexus = LinkResolver.NexusId(mod);
		int? curseForge = LinkResolver.CurseForgeId(mod);
		if (preferred == IconSource.CurseForge && curseForge is { } preferredId)
		{
			return (IconSource.CurseForge, preferredId);
		}
		if (nexus is { } nexusId)
		{
			return (IconSource.Nexus, nexusId);
		}
		return curseForge is { } curseForgeId ? (IconSource.CurseForge, curseForgeId) : null;
	}

	private async Task<string?> QueryCurseForgeThumbnail(int projectId)
	{
		try
		{
			// CFWidget answers 202 while it fetches a project it hasn't seen yet
			using HttpResponseMessage response = await Http.Client.GetAsync(CurseForgeWidget + projectId);
			if (response.StatusCode != HttpStatusCode.OK)
			{
				return null;
			}
			using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
			return json.RootElement.TryGetProperty("thumbnail", out JsonElement url) && url.ValueKind == JsonValueKind.String ? url.GetString() : null;
		}
		catch (Exception ex)
		{
			this.monitor.Log($"Couldn't look up the icon of CurseForge project {projectId}, using the cached one: {ex.Message}", LogLevel.Trace);
			return null;
		}
	}

	private static async Task<Dictionary<int, string>> QueryNexusThumbnails(int[] nexusIds)
	{
		string ids = string.Join(", ", nexusIds.Select(id => $"{{ gameDomain: \"stardewvalley\", modId: {id} }}"));
		string query = $"query {{ legacyModsByDomain(ids: [{ids}]) {{ nodes {{ modId thumbnailUrl }} }} }}";
		using HttpResponseMessage response = await Http.Client.PostAsJsonAsync(NexusGraphQl, new { query });
		response.EnsureSuccessStatusCode();

		using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
		Dictionary<int, string> thumbnails = new();
		JsonElement nodes = json.RootElement.GetProperty("data").GetProperty("legacyModsByDomain").GetProperty("nodes");
		foreach (JsonElement node in nodes.EnumerateArray())
		{
			if (node.TryGetProperty("thumbnailUrl", out JsonElement url) && url.ValueKind == JsonValueKind.String)
			{
				thumbnails[node.GetProperty("modId").GetInt32()] = url.GetString()!;
			}
		}
		return thumbnails;
	}

	// Named after the image, so a new image on the mod page replaces the file
	private async Task<string?> GetCachedFile(IconSource site, int id, string? url)
	{
		string prefix = $"{site.ToString().ToLowerInvariant()}-{id}-";
		string[] cached = Directory.GetFiles(this.cacheFolder, prefix + "*");
		if (url is null)
		{
			return cached.FirstOrDefault();
		}

		string file = Path.Combine(this.cacheFolder, prefix + Path.GetFileName(new Uri(url).AbsolutePath));
		if (!File.Exists(file))
		{
			byte[] bytes = await Http.Client.GetByteArrayAsync(url);
			await File.WriteAllBytesAsync(file, bytes);
			foreach (string old in cached.Where(path => path != file))
			{
				File.Delete(old);
			}
		}
		return file;
	}

	// The game draws without smoothing, so this scales to every size the menu draws
	private bool Add(string modId, string path)
	{
		try
		{
			using SKBitmap? image = SKBitmap.Decode(path);
			if (image is null)
			{
				return false;
			}

			int side = Math.Min(image.Width, image.Height);
			using SKBitmap square = new();
			image.ExtractSubset(square, SKRectI.Create((image.Width - side) / 2, (image.Height - side) / 2, side, side));

			Dictionary<int, Color[]> sizes = new();
			foreach (int size in Sizes)
			{
				using SKBitmap scaled = square.Resize(new SKImageInfo(size, size), SKFilterQuality.High);
				sizes[size] = scaled.Pixels.Select(pixel => Color.FromNonPremultiplied(pixel.Red, pixel.Green, pixel.Blue, pixel.Alpha)).ToArray();
			}
			this.icons[modId] = sizes;
			return true;
		}
		catch (Exception ex)
		{
			this.monitor.Log($"Couldn't load the icon {path}: {ex.Message}", LogLevel.Trace);
			return false;
		}
	}
}
