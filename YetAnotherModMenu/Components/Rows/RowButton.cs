using System;

namespace YetAnotherModMenu.Components.Rows;

internal sealed record RowButton(string Label, Action OnClick, string? HoverText = null);
