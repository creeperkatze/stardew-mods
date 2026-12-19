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
	private TitleButtons buttons = null!;

	public override void Entry(IModHelper helper)
	{
		this.buttons = new TitleButtons(helper.GameContent, helper.Reflection, this.Monitor);

		helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
		helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
		helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
		helper.Events.Input.ButtonPressed += this.OnButtonPressed;
		helper.ConsoleCommands.Add("title_buttons", "Lists the buttons mods added to the title screen.", this.ListButtons);
	}

	public override object GetApi(IModInfo mod)
	{
		return new TitleScreenFrameworkApi(this.buttons, mod.Manifest);
	}

	private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
	{
		this.buttons.SetKnownAreas(KnownButtons.Find(this.Helper.ModRegistry));
	}

	private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
	{
		if (Game1.activeClickableMenu is not TitleMenu title)
		{
			return;
		}
		if (TitleButtons.IsVisible(title))
		{
			this.buttons.Update(title);
		}
		else
		{
			this.buttons.Hide(title);
		}
	}

	private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
	{
		if (Game1.activeClickableMenu is TitleMenu title && TitleButtons.IsVisible(title) && this.buttons.HasShownButtons)
		{
			this.buttons.Draw(e.SpriteBatch, title);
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
		if (this.buttons.TryClick(title, cursor))
		{
			this.Helper.Input.Suppress(e.Button);
		}
	}

	private void ListButtons(string command, string[] args)
	{
		if (this.buttons.Buttons.Count == 0)
		{
			this.Monitor.Log("No mod added a title screen button.", LogLevel.Info);
			return;
		}

		foreach (TitleButton button in this.buttons.Buttons.OrderBy(button => button.Region).ThenBy(button => button.Priority).ThenBy(button => button.ToString()))
		{
			string state = button.Faulted ? "broken" : this.buttons.Shown.Contains(button) ? $"at {button.Component.bounds.X}, {button.Component.bounds.Y}" : "not shown";
			this.Monitor.Log($"{button} in {button.Region} (priority {button.Priority}): {state}", LogLevel.Info);
		}
	}
}
