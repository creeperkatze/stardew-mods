using System;
using System.Collections.Generic;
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

	/// <summary>Icons in <c>assets/icons.png</c>, drawn in the style of the game's sprites, one row per group.</summary>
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

		public static readonly Rectangle Framework = new(0, 16, 16, 16);
		public static readonly Rectangle Optional = new(16, 16, 16, 16);

		/// <summary>The lost book with code on it.</summary>
		public static readonly Rectangle CodeMod = new(0, 32, 16, 16);

		/// <summary>A bag of fertilizer, for content packs of frameworks without their own.</summary>
		public static readonly Rectangle ContentPack = new(16, 32, 16, 16);

		/// <summary>Bags of fertilizer with an emblem, by the UniqueID of the framework the pack is for.</summary>
		public static readonly IReadOnlyDictionary<string, Rectangle> ContentPackFor = new Dictionary<string, Rectangle>(StringComparer.OrdinalIgnoreCase)
		{
			["Pathoschild.ContentPatcher"] = new(32, 32, 16, 16),
			["Esca.FarmTypeManager"] = new(48, 32, 16, 16),
			["PeacefulEnd.CustomCompanions"] = new(64, 32, 16, 16),
			["PeacefulEnd.AlternativeTextures"] = new(80, 32, 16, 16),
			["PeacefulEnd.FashionSense"] = new(96, 32, 16, 16),
			["DIGUS.MailFrameworkMod"] = new(112, 32, 16, 16),
			["Digus.ProducerFrameworkMod"] = new(128, 32, 16, 16),
			["spacechase0.JsonAssets"] = new(144, 32, 16, 16),
			["leroymilo.FurnitureFramework"] = new(160, 32, 16, 16),
			["cat.betterartisangoodicons"] = new(176, 32, 16, 16),
			["PeacefulEnd.Archery"] = new(192, 32, 16, 16),
			["Cherry.ShopTileFramework"] = new(208, 32, 16, 16),
			["PeacefulEnd.SolidFoundations"] = new(224, 32, 16, 16),
			["aedenthorn.CustomOreNodes"] = new(240, 32, 16, 16),
			["Digus.CustomCrystalariumMod"] = new(256, 32, 16, 16),
			["Platonymous.Portraiture"] = new(272, 32, 16, 16),
		};

		/// <summary>Arrows up and down, shaded like the scroll bar's, for the sort button.</summary>
		public static readonly Rectangle Sort = new(0, 48, 16, 16);

		/// <summary>Four tiles like the sort arrows, for the filter that shows every mod.</summary>
		public static readonly Rectangle AllMods = new(16, 48, 15, 15);

		/// <summary>The title screen button as a small board, for Iconic Framework's toolbar.</summary>
		public static readonly Rectangle Toolbar = new(0, 80, 16, 16);

		/// <summary>A quill, for sorting by author.</summary>
		public static readonly Rectangle SortAuthor = new(0, 64, 15, 16);

		/// <summary>The Wall Clock, for sorting by when a mod was installed.</summary>
		public static readonly Rectangle SortInstalled = new(16, 64, 15, 15);
	}

	public static class Chicken
	{
		public const string Asset = "Animals\\White Chicken";

		public static readonly Rectangle Icon = new(0, 0, 16, 16);
	}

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
