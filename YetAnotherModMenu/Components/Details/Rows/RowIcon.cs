using Microsoft.Xna.Framework;

namespace YetAnotherModMenu.Components.Details.Rows;

/// <summary>A small icon from <see cref="Sprites.Icons"/> that explains itself on hover.</summary>
internal sealed record RowIcon(Rectangle Source, string HoverText);
