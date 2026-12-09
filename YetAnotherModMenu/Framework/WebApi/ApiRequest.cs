namespace YetAnotherModMenu.Framework.WebApi;

internal sealed record ApiRequest(ApiModRequest[] Mods, string ApiVersion, string GameVersion, string Platform, bool IncludeExtendedMetadata);
