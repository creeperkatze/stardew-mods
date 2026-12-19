using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using TitleScreenFramework.Framework;

namespace TitleScreenFramework.Api;

/// <summary>The API for one mod, so its buttons belong to it.</summary>
public sealed class TitleScreenFrameworkApi : ITitleScreenFrameworkApi
{
	private readonly TitleButtons buttons;
	private readonly IManifest owner;

	internal TitleScreenFrameworkApi(TitleButtons buttons, IManifest owner)
	{
		this.buttons = buttons;
		this.owner = owner;
	}

	public void AddButton(
		string id,
		string texture,
		Rectangle normal,
		Rectangle hover,
		Action onClick,
		Action<SpriteBatch, Rectangle, Color>? drawOverlay = null,
		Func<bool>? isShown = null,
		int priority = 0,
		string? region = null,
		float scale = 0,
		Func<Rectangle, Point>? getPosition = null
	)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			throw new ArgumentException("A button needs an ID.", nameof(id));
		}
		if (string.IsNullOrWhiteSpace(texture))
		{
			throw new ArgumentException("A button needs a texture.", nameof(texture));
		}
		if (normal.Width <= 0 || normal.Height <= 0 || hover.Width <= 0 || hover.Height <= 0)
		{
			throw new ArgumentException("A button's sprites can't be empty.", nameof(normal));
		}
		ArgumentNullException.ThrowIfNull(onClick);
		if (scale < 0)
		{
			throw new ArgumentException("A button's scale can't be negative.", nameof(scale));
		}

		Region where = Region.BottomLeft;
		if (region is not null && !RegionExtensions.TryParse(region, out where))
		{
			throw new ArgumentException($"Unknown region '{region}', use one of: {string.Join(", ", Enum.GetNames<Region>())}.", nameof(region));
		}
		if (where == Region.Custom && getPosition is null)
		{
			throw new ArgumentException("A button in the Custom region needs getPosition.", nameof(getPosition));
		}
		if (scale == 0)
		{
			scale = where.IsTop() ? 4f : 3f;
		}

		this.buttons.Add(new TitleButton(this.owner, id, where, texture, normal, hover, scale, onClick, drawOverlay, isShown, getPosition, priority));
	}

	/// <summary>The version of this method without a region, which mods that copied the first version of the API still call.</summary>
	public void AddButton(string id, string texture, Rectangle normal, Rectangle hover, Action onClick, Action<SpriteBatch, Rectangle, Color>? drawOverlay, Func<bool>? isShown, int priority)
	{
		this.AddButton(id, texture, normal, hover, onClick, drawOverlay, isShown, priority, null, 0, null);
	}

	public void RemoveButton(string id)
	{
		this.buttons.Remove(this.owner, id);
	}
}
