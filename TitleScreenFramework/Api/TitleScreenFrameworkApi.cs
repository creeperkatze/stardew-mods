using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using TitleScreenFramework.Framework;

namespace TitleScreenFramework.Api;

/// <summary>The API for one mod, so its buttons belong to it.</summary>
public sealed class TitleScreenFrameworkApi : ITitleScreenFrameworkApi
{
	private readonly TitleCorner corner;
	private readonly IManifest owner;

	internal TitleScreenFrameworkApi(TitleCorner corner, IManifest owner)
	{
		this.corner = corner;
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
		int priority = 0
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

		this.corner.Add(new CornerButton(this.owner, id, texture, normal, hover, onClick, drawOverlay, isShown, priority));
	}

	public void RemoveButton(string id)
	{
		this.corner.Remove(this.owner, id);
	}
}
