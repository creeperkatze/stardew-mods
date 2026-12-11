using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu.Components;

internal static class StatusIcons
{
	public const int Size = 16;

	/// <summary>Draws the icon for a state centred on a point and returns where it was drawn, or nothing if the state has no icon.</summary>
	public static Rectangle Draw(SpriteBatch b, UpdateState state, Point center, int scale, Color? tint = null)
	{
		if (Source(state) is not { } source)
		{
			return Rectangle.Empty;
		}
		Rectangle area = new(center.X - Size * scale / 2, center.Y - Size * scale / 2, Size * scale, Size * scale);
		b.Draw(Game1.content.Load<Texture2D>(Sprites.Icons.Asset), area, source, tint ?? Color.White);
		return area;
	}

	public static bool Has(UpdateState state)
	{
		return Source(state) is not null;
	}

	public static string? Text(UpdateCheck update)
	{
		return update.State switch
		{
			UpdateState.UpdateAvailable => I18n.Status_Update(update.NewVersion),
			UpdateState.Failed => I18n.Status_Failed(),
			UpdateState.Checking => I18n.Status_Checking(),
			UpdateState.UpToDate => I18n.Status_UpToDate(),
			UpdateState.NoSources => I18n.Status_NoSources(),
			UpdateState.Disabled => I18n.Status_Disabled(),
			_ => null,
		};
	}

	public static string? GroupText(UpdateState state)
	{
		return state switch
		{
			UpdateState.UpdateAvailable => I18n.Group_Status_Update(),
			UpdateState.Failed => I18n.Group_Status_Failed(),
			UpdateState.UpToDate => I18n.Status_UpToDate(),
			UpdateState.NoSources => I18n.Group_Status_NoSources(),
			_ => null,
		};
	}

	private static Rectangle? Source(UpdateState state)
	{
		return state switch
		{
			UpdateState.UpdateAvailable => Sprites.Icons.UpdateAvailable,
			UpdateState.UpToDate => Sprites.Icons.UpToDate,
			UpdateState.Failed => Sprites.Icons.Failed,
			UpdateState.NoSources => Sprites.Icons.NoSources,
			_ => null,
		};
	}
}
