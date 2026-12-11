namespace YetAnotherModMenu.Components.List;

/// <summary>A card in the mod list.</summary>
internal abstract record ListItem
{
	/// <summary>The mod or group the card is for.</summary>
	public abstract object Target { get; }
}
