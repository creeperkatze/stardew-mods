namespace YetAnotherModMenu.Framework;

internal sealed record ModDependency(string UniqueId, string? MinimumVersion, bool IsRequired);
