namespace YetAnotherModMenu.Framework.WebApi;

internal sealed record ApiModRequest(string Id, string[] UpdateKeys, string InstalledVersion);
