using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using StardewModdingAPI;
using StardewValley;
using YetAnotherModMenu.Framework.Mods;
using YetAnotherModMenu.Framework.Updates.WebApi;

namespace YetAnotherModMenu.Framework.Updates;

// Uses the SMAPI web API like SMAPI's own update checks
internal static class UpdateChecker
{
	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
	};

	public static async Task CheckAsync(ModCatalog catalog, IMonitor monitor)
	{
		List<InstalledMod> mods = catalog.Mods.Where(mod => mod.Kind != ModKind.Game).ToList();
		foreach (InstalledMod mod in mods)
		{
			mod.Update = UpdateCheck.Checking;
		}
		catalog.MarkChanged();

		try
		{
			ApiRequest request = new(
				mods.Select(mod => new ApiModRequest(mod.UniqueId, mod.UpdateKeys, mod.Version)).ToArray(),
				Constants.ApiVersion.ToString(),
				Game1.version,
				Constants.TargetPlatform.ToString(),
				IncludeExtendedMetadata: true
			);
			string url = $"https://smapi.io/api/v{Constants.ApiVersion}/mods";
			using HttpResponseMessage response = await Http.Client.PostAsJsonAsync(url, request, JsonOptions);
			response.EnsureSuccessStatusCode();
			ApiModResult[] results = await response.Content.ReadFromJsonAsync<ApiModResult[]>(JsonOptions) ?? Array.Empty<ApiModResult>();

			Dictionary<string, ApiModResult> byId = new(StringComparer.OrdinalIgnoreCase);
			foreach (ApiModResult result in results)
			{
				byId.TryAdd(result.Id, result);
			}
			foreach (InstalledMod mod in mods)
			{
				mod.Update = Interpret(mod, byId.GetValueOrDefault(mod.UniqueId));
			}
		}
		catch (Exception ex)
		{
			monitor.Log($"Couldn't check for updates: {ex.Message}", LogLevel.Warn);
			UpdateCheck failed = new(UpdateState.Failed, errors: new[] { ex.Message });
			foreach (InstalledMod mod in mods)
			{
				mod.Update = failed;
			}
		}

		catalog.MarkChanged();
	}

	private static UpdateCheck Interpret(InstalledMod mod, ApiModResult? result)
	{
		if (result is null)
		{
			return new UpdateCheck(UpdateState.Failed);
		}

		string[] errors = result.Errors ?? Array.Empty<string>();
		if (result.SuggestedUpdate?.Version is { } version)
		{
			return new UpdateCheck(UpdateState.UpdateAvailable, version, result.SuggestedUpdate.Url, errors, result.Metadata);
		}
		if (result.Metadata?.Main is not null)
		{
			return new UpdateCheck(UpdateState.UpToDate, errors: errors, metadata: result.Metadata);
		}
		if (mod.UpdateKeys.Length == 0)
		{
			return new UpdateCheck(UpdateState.NoSources, errors: errors, metadata: result.Metadata);
		}
		return new UpdateCheck(errors.Length > 0 ? UpdateState.Failed : UpdateState.UpToDate, errors: errors, metadata: result.Metadata);
	}
}
