namespace YetAnotherModMenu.Framework.Updates.WebApi;

internal sealed record ApiModRequest(string Id, string[] UpdateKeys, string InstalledVersion);
