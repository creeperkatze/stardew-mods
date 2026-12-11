using System;
using Microsoft.Xna.Framework;

namespace YetAnotherModMenu.Components.Details.Rows;

/// <summary>A button drawn whole from <see cref="Sprites.Cursors2"/> that names itself on hover.</summary>
internal sealed record RowIconButton(Rectangle Source, string HoverText, Action OnClick);
