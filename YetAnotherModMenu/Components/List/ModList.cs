using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using YetAnotherModMenu.Framework.Mods;
using YetAnotherModMenu.Framework.Updates;

namespace YetAnotherModMenu.Components.List;

internal sealed class ModList
{
	private const int CardHeight = 100;
	private const int CardGap = 8;
	private const int IconSize = 64;
	private const int Padding = 18;
	private const int NestIndent = 40;
	private const int TreeWidth = 4;
	private const int StatusScale = 3;
	private const int StackStep = 8;

	private static readonly Color TreeColor = new(133, 54, 5);

	private readonly ModIcons icons;
	private readonly Action<ListItem?> onSelected;
	private readonly Action<ModGroup> onToggle;
	private readonly ScrollBar scrollBar = new();
	private IReadOnlyList<ListItem> items = Array.Empty<ListItem>();
	private Rectangle bounds;
	private Rectangle cardArea;

	public ModList(ModIcons icons, Action<ListItem?> onSelected, Action<ModGroup> onToggle)
	{
		this.icons = icons;
		this.onSelected = onSelected;
		this.onToggle = onToggle;
	}

	public ListItem? Selected { get; private set; }

	public Rectangle? SelectedBounds
	{
		get
		{
			foreach ((ListItem item, Rectangle card) in this.VisibleCards())
			{
				if (item.Target == this.Selected?.Target)
				{
					return Rectangle.Intersect(card with { Height = CardHeight }, this.cardArea);
				}
			}
			return null;
		}
	}

	public void SetBounds(Rectangle area)
	{
		this.bounds = area;
		this.scrollBar.SetBounds(new Rectangle(area.Right - ScrollBar.Width, area.Y, ScrollBar.Width, area.Height));
		this.UpdateScrollBar();
	}

	public void SetItems(IReadOnlyList<ListItem> list)
	{
		ListItem? previous = this.Selected;
		this.items = list;
		this.UpdateScrollBar();

		// A mod hidden in a group that was just closed passes the selection on to its group
		ListItem? next = previous is null ? null : this.Find(previous.Target);
		if (next is null && previous is ModItem { Mod: var mod })
		{
			next = list.OfType<GroupItem>().FirstOrDefault(item => item.Group.Mods.Contains(mod));
		}
		next ??= list.Count > 0 ? list[0] : null;

		// Cards are rebuilt on every change, so only tell others when the mod or group changes
		this.Selected = next;
		if (previous?.Target != next?.Target)
		{
			this.onSelected(next);
		}
		this.ScrollTo(next);
	}

	public bool Shows(object target)
	{
		return this.Find(target) is not null;
	}

	public void Select(object? target)
	{
		ListItem? item = target is null ? null : this.Find(target);
		if (this.Selected?.Target == item?.Target)
		{
			return;
		}
		this.Selected = item;
		this.ScrollTo(item);
		this.onSelected(item);
	}

	public bool Move(int delta)
	{
		if (this.items.Count == 0)
		{
			return false;
		}
		int index = this.Selected is null ? 0 : this.IndexOf(this.Selected.Target) + delta;
		ListItem next = this.items[Math.Clamp(index, 0, this.items.Count - 1)];
		if (next.Target == this.Selected?.Target)
		{
			return false;
		}
		Game1.playSound("shiny4");
		this.Select(next.Target);
		return true;
	}

	public bool Contains(Point point)
	{
		return this.bounds.Contains(point);
	}

	public void Scroll(int cards)
	{
		this.scrollBar.Offset += cards * (CardHeight + CardGap);
	}

	public bool Click(Point point)
	{
		if (this.scrollBar.Click(point, CardHeight + CardGap))
		{
			return true;
		}

		foreach ((ListItem item, Rectangle card) in this.VisibleCards())
		{
			if (!this.Hits(card, point))
			{
				continue;
			}
			if (item.Target != this.Selected?.Target)
			{
				Game1.playSound("smallSelect");
				this.Select(item.Target);
			}
			if (item is GroupItem group)
			{
				this.onToggle(group.Group);
			}
			return true;
		}
		return false;
	}

	public void Drag(int y)
	{
		this.scrollBar.Drag(y);
	}

	public void Release()
	{
		this.scrollBar.Release();
	}

	public string? HoverText(Point mouse)
	{
		foreach ((ListItem item, Rectangle card) in this.VisibleCards())
		{
			if (this.cardArea.Contains(mouse) && StatusBounds(card with { Height = CardHeight }).Contains(mouse))
			{
				return item switch
				{
					ModItem mod when StatusIcons.Has(mod.Mod.Update.State) => StatusIcons.Text(mod.Mod.Update),
					GroupItem group => StatusIcons.GroupText(UpdateSummary.ForGroup(group.Group.Mods)),
					_ => null,
				};
			}
		}
		return null;
	}

	public void Draw(SpriteBatch b, Point mouse)
	{
		if (this.items.Count == 0)
		{
			DrawHelper.MutedText(b, I18n.List_Empty(), new Vector2(this.cardArea.X + 8, this.cardArea.Y + 8));
			return;
		}

		// Cards at the edges are cut off like in the game's scrolling menus
		Rectangle scissor = b.GraphicsDevice.ScissorRectangle;
		b.End();
		b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, Utility.ScissorEnabled);
		b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(this.cardArea, b.GraphicsDevice.Viewport.Bounds);
		foreach ((ListItem item, Rectangle card) in this.VisibleCards())
		{
			if (item is ModItem { Tree: not TreeLine.None } nested)
			{
				this.DrawTree(b, card, nested.Tree);
			}

			// The game tints this row background Wheat when it's picked
			Color tint = item.Target == this.Selected?.Target ? Color.Wheat : this.Hits(card, mouse) ? DrawHelper.HoverTint : Color.White;
			Rectangle face = card with { Height = CardHeight };
			DrawStack(b, card, StackLayers(item), tint);
			DrawHelper.Box(b, Sprites.Cursors.Card, face, tint);
			Rectangle icon = new(face.X + Padding, face.Y + (face.Height - IconSize) / 2, IconSize, IconSize);
			switch (item)
			{
				case ModItem mod:
					this.icons.Draw(b, mod.Mod, icon);
					DrawText(b, face, mod.Mod.Update.State, mod.Mod.Name, OneLine(mod.Mod.Description));
					break;
				case GroupItem group:
					this.icons.DrawGroup(b, group.Group, icon);
					DrawText(b, face, UpdateSummary.ForGroup(group.Group.Mods), group.Group.Name, I18n.Group_Count(group.Group.Mods.Count));
					break;
			}
		}
		b.End();
		b.GraphicsDevice.ScissorRectangle = scissor;
		b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
		this.scrollBar.Draw(b);
	}

	private bool Hits(Rectangle card, Point point)
	{
		return card.Contains(point) && this.cardArea.Contains(point);
	}

	// A closed group looks like a pile of one card per mod under its own card
	private static int StackLayers(ListItem item)
	{
		return item is GroupItem { Expanded: false } group ? group.Group.Mods.Count : 0;
	}

	private static int SlotHeight(ListItem item)
	{
		return CardHeight + StackLayers(item) * StackStep;
	}

	private static void DrawStack(SpriteBatch b, Rectangle slot, int layers, Color tint)
	{
		for (int layer = layers; layer > 0; layer--)
		{
			int offset = layer * StackStep;
			DrawHelper.Box(b, Sprites.Cursors.Card, new Rectangle(slot.X + offset, slot.Y + offset, slot.Width - offset, CardHeight), tint);
		}
	}

	private static void DrawText(SpriteBatch b, Rectangle card, UpdateState state, string name, string meta)
	{
		int textX = card.X + Padding + IconSize + 16;
		int textRight = card.Right - Padding;
		int nameY = card.Y + (card.Height - DrawHelper.LineHeight * 2) / 2;

		Rectangle status = StatusIcons.Draw(b, state, StatusCenter(card), StatusScale);
		if (status != Rectangle.Empty)
		{
			textRight = status.X - 8;
		}

		DrawHelper.BoldText(b, DrawHelper.Fit(name, textRight - textX), new Vector2(textX, nameY), DrawHelper.TextColor);
		DrawHelper.MutedText(b, DrawHelper.Fit(meta, textRight - textX), new Vector2(textX, nameY + DrawHelper.LineHeight));
	}

	// Each card draws its own piece, so the tree stays whole while scrolling
	private void DrawTree(SpriteBatch b, Rectangle card, TreeLine tree)
	{
		int x = this.cardArea.X + (NestIndent - TreeWidth) / 2;
		int top = card.Y - CardGap;
		int branchY = card.Center.Y - TreeWidth / 2;
		int bottom = tree == TreeLine.LastBranch ? branchY + TreeWidth : card.Bottom;
		b.Draw(Game1.staminaRect, new Rectangle(x, top, TreeWidth, bottom - top), TreeColor);
		b.Draw(Game1.staminaRect, new Rectangle(x, branchY, card.X - x, TreeWidth), TreeColor);
	}

	private static string OneLine(string text)
	{
		return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
	}

	private static Point StatusCenter(Rectangle card)
	{
		return new Point(card.Right - Padding - StatusIcons.Size * StatusScale / 2, card.Center.Y);
	}

	private static Rectangle StatusBounds(Rectangle card)
	{
		int size = StatusIcons.Size * StatusScale;
		Point center = StatusCenter(card);
		return new Rectangle(center.X - size / 2, center.Y - size / 2, size, size);
	}

	private IEnumerable<(ListItem Item, Rectangle Card)> VisibleCards()
	{
		int y = this.cardArea.Y - this.scrollBar.Offset;
		foreach (ListItem item in this.items)
		{
			int height = SlotHeight(item);
			if (y >= this.cardArea.Bottom)
			{
				yield break;
			}
			if (y + height > this.cardArea.Y)
			{
				int indent = item is ModItem { Tree: not TreeLine.None } ? NestIndent : 0;
				yield return (item, new Rectangle(this.cardArea.X + indent, y, this.cardArea.Width - indent, height));
			}
			y += height + CardGap;
		}
	}

	private int TopOf(int index)
	{
		return this.items.Take(index).Sum(item => SlotHeight(item) + CardGap);
	}

	private void UpdateScrollBar()
	{
		this.scrollBar.Total = Math.Max(0, this.TopOf(this.items.Count) - CardGap);
		this.scrollBar.Visible = this.bounds.Height;
		this.scrollBar.Offset = this.scrollBar.Offset;

		// Cards are as high at any width, so the scroll bar only takes space when it's needed
		int scrollBarWidth = this.scrollBar.IsNeeded ? ScrollBar.Width + 12 : 0;
		this.cardArea = this.bounds with { Width = this.bounds.Width - scrollBarWidth };
	}

	private void ScrollTo(ListItem? item)
	{
		if (item is null)
		{
			return;
		}
		int index = this.IndexOf(item.Target);
		int top = this.TopOf(index);
		int bottom = top + SlotHeight(this.items[index]);
		if (top < this.scrollBar.Offset)
		{
			this.scrollBar.Offset = top;
		}
		else if (bottom > this.scrollBar.Offset + this.cardArea.Height)
		{
			this.scrollBar.Offset = bottom - this.cardArea.Height;
		}
	}

	private ListItem? Find(object target)
	{
		int index = this.IndexOf(target);
		return index < 0 ? null : this.items[index];
	}

	private int IndexOf(object target)
	{
		for (int i = 0; i < this.items.Count; i++)
		{
			if (this.items[i].Target == target)
			{
				return i;
			}
		}
		return -1;
	}
}
