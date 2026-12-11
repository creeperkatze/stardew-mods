using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using YetAnotherModMenu.Framework.Icons;
using YetAnotherModMenu.Framework.Mods;

namespace YetAnotherModMenu.Components;

internal sealed class ModIcons
{
	private const int ImageInset = 4;
	private const int CountScale = 4;

	private readonly IconStore store;
	private readonly Dictionary<(string ModId, int Size), (Color[] Pixels, Texture2D Texture)> textures = new();

	public ModIcons(IconStore store)
	{
		this.store = store;
	}

	public void Draw(SpriteBatch b, InstalledMod mod, Rectangle area)
	{
		DrawHelper.Box(b, Sprites.Cursors.PlainBox, area, Color.White);

		if (mod.Kind == ModKind.Game)
		{
			DrawSprite(b, Game1.content.Load<Texture2D>(Sprites.Chicken.Asset), Sprites.Chicken.Icon, area);
		}
		else if (mod.IsPartOfSmapi)
		{
			DrawSprite(b, Game1.content.Load<Texture2D>(Sprites.Pufferchick.Asset), Sprites.Pufferchick.Icon, area);
		}
		else if (this.GetTexture(mod, area.Width - ImageInset * 2) is { } texture)
		{
			b.Draw(texture, new Rectangle(area.X + ImageInset, area.Y + ImageInset, area.Width - ImageInset * 2, area.Height - ImageInset * 2), Color.White);
		}
		else
		{
			DrawSprite(b, Game1.content.Load<Texture2D>(Sprites.Icons.Asset), Sprites.Icons.Placeholder, area);
		}
	}

	/// <summary>Draws a group as the icon of one of its mods with the number of mods in the corner, like an item stack.</summary>
	public void DrawGroup(SpriteBatch b, ModGroup group, Rectangle area)
	{
		InstalledMod shown = group.Mods.FirstOrDefault(mod => this.GetTexture(mod, area.Width - ImageInset * 2) is not null) ?? group.Mods[0];
		this.Draw(b, shown, area);

		int count = group.Mods.Count;
		int width = Utility.getWidthOfTinyDigitString(count, CountScale);
		Utility.drawTinyDigits(count, b, new Vector2(area.Right - width - 2, area.Bottom - 7 * CountScale - 2), CountScale, 1f, Color.White);
	}

	// Whole multiples keep the sprite's pixels even
	private static void DrawSprite(SpriteBatch b, Texture2D texture, Rectangle source, Rectangle area)
	{
		int scale = area.Width >= 96 ? 4 : 3;
		Point size = new(source.Width * scale, source.Height * scale);
		b.Draw(texture, new Rectangle(area.Center.X - size.X / 2, area.Center.Y - size.Y / 2, size.X, size.Y), source, Color.White);
	}

	private Texture2D? GetTexture(InstalledMod mod, int size)
	{
		int nearest = IconStore.Sizes.OrderBy(available => Math.Abs(available - size)).First();
		Color[]? pixels = this.store.Get(mod.UniqueId, nearest);
		bool cached = this.textures.TryGetValue((mod.UniqueId, nearest), out (Color[] Pixels, Texture2D Texture) entry);
		if (cached && entry.Pixels == pixels)
		{
			return entry.Texture;
		}

		// The icon changed or went away since the texture was made
		if (cached)
		{
			entry.Texture.Dispose();
			this.textures.Remove((mod.UniqueId, nearest));
		}
		if (pixels is null)
		{
			return null;
		}
		Texture2D texture = new(Game1.graphics.GraphicsDevice, nearest, nearest);
		texture.SetData(pixels);
		this.textures[(mod.UniqueId, nearest)] = (pixels, texture);
		return texture;
	}
}
