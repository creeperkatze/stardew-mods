using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley.Menus;

namespace TitleScreenFramework.Framework;

/// <summary>A button a mod added to the title screen.</summary>
internal sealed class TitleButton
{
	public IManifest Owner { get; }
	public string Id { get; }
	public Region Region { get; }
	public string Texture { get; }
	public Rectangle Normal { get; }
	public Rectangle Hover { get; }
	public float Scale { get; }
	public Action OnClick { get; }
	public Action<SpriteBatch, Rectangle, Color>? DrawOverlay { get; }
	public Func<bool>? IsShown { get; }
	public Func<Rectangle, Point>? GetPosition { get; }
	public int Priority { get; }

	/// <summary>Set once the button breaks, so it doesn't fill the log every frame.</summary>
	public bool Faulted { get; set; }

	/// <summary>Set once there was no room for the button, so that is only logged once.</summary>
	public bool NoRoomLogged { get; set; }

	public ClickableTextureComponent Component { get; }

	public Point Size => new((int)(this.Normal.Width * this.Scale), (int)(this.Normal.Height * this.Scale));

	public TitleButton(
		IManifest owner,
		string id,
		Region region,
		string texture,
		Rectangle normal,
		Rectangle hover,
		float scale,
		Action onClick,
		Action<SpriteBatch, Rectangle, Color>? drawOverlay,
		Func<bool>? isShown,
		Func<Rectangle, Point>? getPosition,
		int priority
	)
	{
		this.Owner = owner;
		this.Id = id;
		this.Region = region;
		this.Texture = texture;
		this.Normal = normal;
		this.Hover = hover;
		this.Scale = scale;
		this.OnClick = onClick;
		this.DrawOverlay = drawOverlay;
		this.IsShown = isShown;
		this.GetPosition = getPosition;
		this.Priority = priority;
		this.Component = new ClickableTextureComponent(Rectangle.Empty, null, normal, scale);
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
