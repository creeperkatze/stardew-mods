namespace YetAnotherModMenu.Framework.Updates.WebApi;

internal sealed record ApiRequest(ApiModRequest[] Mods, string ApiVersion, string GameVersion, string Platform, bool IncludeExtendedMetadata);
