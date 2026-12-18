using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley.Menus;

namespace TitleScreenFramework.Framework;

/// <summary>A button a mod added to the title screen's corner.</summary>
internal sealed class CornerButton
{
	public IManifest Owner { get; }
	public string Id { get; }
	public string Texture { get; }
	public Rectangle Normal { get; }
	public Rectangle Hover { get; }
	public Action OnClick { get; }
	public Action<SpriteBatch, Rectangle, Color>? DrawOverlay { get; set; }
	public Func<bool>? IsShown { get; set; }
	public int Priority { get; }

	/// <summary>Set once the button breaks, so it doesn't fill the log every frame.</summary>
	public bool Faulted { get; set; }

	public ClickableTextureComponent Component { get; }

	public CornerButton(IManifest owner, string id, string texture, Rectangle normal, Rectangle hover, Action onClick, Action<SpriteBatch, Rectangle, Color>? drawOverlay, Func<bool>? isShown, int priority)
	{
		this.Owner = owner;
		this.Id = id;
		this.Texture = texture;
		this.Normal = normal;
		this.Hover = hover;
		this.OnClick = onClick;
		this.DrawOverlay = drawOverlay;
		this.IsShown = isShown;
		this.Priority = priority;
		this.Component = new ClickableTextureComponent(Rectangle.Empty, null, normal, TitleCorner.Scale);
	}

	public bool Is(IManifest owner, string id)
	{
		return string.Equals(this.Owner.UniqueID, owner.UniqueID, StringComparison.OrdinalIgnoreCase) && this.Id == id;
	}

	public override string ToString()
	{
		return $"{this.Owner.UniqueID}/{this.Id}";
	}
}
