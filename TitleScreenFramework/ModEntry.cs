using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using TitleScreenFramework.Api;
using TitleScreenFramework.Framework;

namespace TitleScreenFramework;

internal sealed class ModEntry : Mod
{
	private TitleCorner corner = null!;

	public override void Entry(IModHelper helper)
	{
		this.corner = new TitleCorner(helper.GameContent, helper.Reflection, this.Monitor);

		helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
		helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
		helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
		helper.Events.Input.ButtonPressed += this.OnButtonPressed;
		helper.ConsoleCommands.Add("title_buttons", "Lists the buttons mods added to the title screen's corner.", this.ListButtons);
	}

	public override object GetApi(IModInfo mod)
	{
		return new TitleScreenFrameworkApi(this.corner, mod.Manifest);
	}

	private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
	{
		this.corner.SetKnownAreas(KnownCornerButtons.Find(this.Helper.ModRegistry));
	}

	private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
	{
		if (Game1.activeClickableMenu is not TitleMenu title)
		{
			return;
		}
		if (TitleCorner.IsVisible(title))
		{
			this.corner.Update(title);
		}
		else
		{
			this.corner.Hide(title);
		}
	}

	private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
	{
		if (Game1.activeClickableMenu is TitleMenu title && TitleCorner.IsVisible(title) && this.corner.HasShownButtons)
		{
			this.corner.Draw(e.SpriteBatch, title);
			title.drawMouse(e.SpriteBatch);
		}
	}

	private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
	{
		if (e.Button is not (SButton.MouseLeft or SButton.ControllerA) || Game1.activeClickableMenu is not TitleMenu title)
		{
			return;
		}

		Point cursor = Utility.Vector2ToPoint(e.Cursor.GetScaledScreenPixels());
		if (this.corner.TryClick(title, cursor))
		{
			this.Helper.Input.Suppress(e.Button);
		}
	}

	private void ListButtons(string command, string[] args)
	{
		if (this.corner.Buttons.Count == 0)
		{
			this.Monitor.Log("No mod added a title screen button.", LogLevel.Info);
			return;
		}

		foreach (CornerButton button in this.corner.Buttons.OrderBy(button => button.Priority).ThenBy(button => button.ToString()))
		{
			string state = button.Faulted ? "broken" : this.corner.Shown.Contains(button) ? $"at {button.Component.bounds.X}, {button.Component.bounds.Y}" : "not shown";
			this.Monitor.Log($"{button} (priority {button.Priority}): {state}", LogLevel.Info);
		}
	}
}
