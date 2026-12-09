using Microsoft.Xna.Framework;

namespace YetAnotherModMenu.Components;

internal static class Sprites
{
	/// <summary>Sprites in <c>Game1.mouseCursors</c>.</summary>
	public static class Cursors
	{
		/// <summary>The row background of shops, the quest log and save slots.</summary>
		public static readonly Rectangle Card = new(384, 396, 15, 15);

		public static readonly Rectangle PlainBox = new(403, 373, 9, 9);
		public static readonly Rectangle Button = new(432, 439, 9, 9);
		public static readonly Rectangle ScrollUp = new(421, 459, 11, 12);
		public static readonly Rectangle ScrollDown = new(421, 472, 11, 12);
		public static readonly Rectangle ScrollTrack = new(403, 383, 6, 6);
		public static readonly Rectangle ScrollThumb = new(435, 463, 6, 10);
	}

	/// <summary>Sprites in <c>Game1.mouseCursors2</c>.</summary>
	public static class Cursors2
	{
		/// <summary>The advanced options button in character creation, a wrench on a button.</summary>
		public static readonly Rectangle Configure = new(154, 154, 20, 20);
	}

	/// <summary>Status icons in <c>assets/icons.png</c>, drawn in the style of the game's sprites.</summary>
	public static class Icons
	{
		public const string Asset = "Mods/Creeperkatze.YetAnotherModMenu/Icons";
		public const string File = "assets/icons.png";

		public static readonly Rectangle UpdateAvailable = new(0, 0, 16, 16);
		public static readonly Rectangle UpToDate = new(16, 0, 16, 16);
		public static readonly Rectangle Failed = new(32, 0, 16, 16);
		public static readonly Rectangle NoSources = new(48, 0, 16, 16);

		/// <summary>The no update keys icon in grey, for mods without an icon.</summary>
		public static readonly Rectangle Placeholder = new(64, 0, 16, 16);

		public static readonly Rectangle Framework = new(80, 0, 16, 16);
		public static readonly Rectangle Optional = new(96, 0, 16, 16);

		/// <summary>The title screen button as a small board, for Iconic Framework's toolbar.</summary>
		public static readonly Rectangle Toolbar = new(112, 0, 16, 16);
	}

	public static class Chicken
	{
		public const string Asset = "Animals\\White Chicken";

		public static readonly Rectangle Icon = new(0, 0, 16, 16);
	}

	/// <summary>SMAPI's mascot from smapi.io, in <c>assets/pufferchick.png</c>.</summary>
	public static class Pufferchick
	{
		public const string Asset = "Mods/Creeperkatze.YetAnotherModMenu/Pufferchick";
		public const string File = "assets/pufferchick.png";

		public static readonly Rectangle Icon = new(0, 0, 19, 19);
	}

	public static class TitleButton
	{
		public const string Asset = "Mods/Creeperkatze.YetAnotherModMenu/TitleButton";
		public const string File = "assets/button.png";

		public static readonly Rectangle Normal = new(0, 0, 27, 25);
		public static readonly Rectangle Hover = new(27, 0, 27, 25);
	}
}
