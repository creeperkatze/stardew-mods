namespace YetAnotherModMenu.Framework.Mods;

internal sealed record ModDependency(string UniqueId, string? MinimumVersion, bool IsRequired);
