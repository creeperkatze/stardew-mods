using System;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed record RowButton(string Label, Action OnClick, string? HoverText = null);
