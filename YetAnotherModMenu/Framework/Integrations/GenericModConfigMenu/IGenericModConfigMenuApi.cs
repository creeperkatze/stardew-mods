using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;

namespace YetAnotherModMenu.Framework.Integrations.GenericModConfigMenu;

/// <summary>The part of Generic Mod Config Menu's API this mod uses.</summary>
public interface IGenericModConfigMenuApi
{
	void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

	void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);

	void AddTextOption(IManifest mod, Func<string> getValue, Action<string> setValue, Func<string> name, Func<string>? tooltip = null, string[]? allowedValues = null, Func<string, string>? formatAllowedValue = null, string? fieldId = null);

	void AddComplexOption(IManifest mod, Func<string> name, Action<SpriteBatch, Vector2> draw, Func<string>? tooltip = null, Action? beforeMenuOpened = null, Action? beforeSave = null, Action? afterSave = null, Action? beforeReset = null, Action? afterReset = null, Action? beforeMenuClosed = null, Func<int>? height = null, string? fieldId = null);

	void OpenModMenu(IManifest mod);

	void OpenModMenuAsChildMenu(IManifest mod);
}
