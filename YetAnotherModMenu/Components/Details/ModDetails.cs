using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using YetAnotherModMenu.Components.Details.Rows;
using YetAnotherModMenu.Components.List;
using YetAnotherModMenu.Framework;
using YetAnotherModMenu.Framework.Mods;
using YetAnotherModMenu.Framework.Text;
using YetAnotherModMenu.Framework.Updates;
using YetAnotherModMenu.Framework.Updates.WebApi;

namespace YetAnotherModMenu.Components.Details;

internal sealed class ModDetails
{
	private const int Padding = 28;
	private const int SectionGap = 12;

	private static readonly Regex HtmlTag = new("<[^>]+>");

	private readonly ModCatalog catalog;
	private readonly ModIcons icons;
	private readonly Func<InstalledMod, bool> hasConfig;
	private readonly Action<InstalledMod> select;
	private readonly Action<InstalledMod> openConfig;
	private readonly ScrollBar scrollBar = new();
	private readonly List<Target> targets = new();
	private List<DetailRow> rows = new();
	private int[] rowTops = { 0 };
	private int focus = -1;
	private ListItem? shown;
	private int shownRevision = -1;
	private Rectangle bounds;
	private Rectangle content;

	public ModDetails(ModCatalog catalog, ModIcons icons, Func<InstalledMod, bool> hasConfig, Action<InstalledMod> select, Action<InstalledMod> openConfig)
	{
		this.catalog = catalog;
		this.icons = icons;
		this.hasConfig = hasConfig;
		this.select = select;
		this.openConfig = openConfig;
	}

	public bool HasControllerTarget => this.focus >= 0;

	/// <summary>Where the controller is, or the scroll bar while no target is in view.</summary>
	public Rectangle? ControllerFocus => this.focus >= 0 ? this.OnScreen(this.targets[this.focus]) : this.scrollBar.IsNeeded ? this.scrollBar.Thumb : null;

	public void SetBounds(Rectangle area)
	{
		this.bounds = area;
		this.scrollBar.SetBounds(new Rectangle(area.Right - Padding - ScrollBar.Width + 8, area.Y + Padding - 8, ScrollBar.Width, area.Height - Padding * 2 + 16));
		this.Rebuild();
	}

	public void Show(ListItem? item)
	{
		this.shown = item;
		this.scrollBar.Offset = 0;
		this.focus = -1;
		this.Rebuild();
	}

	/// <summary>Moves the controller in from the side, to the target closest in height to where it was or else the first one in view.</summary>
	/// <returns>Whether there's anything to move to.</returns>
	public bool EnterFocus(Rectangle? from = null)
	{
		List<int> visible = this.VisibleTargets();
		if (visible.Count == 0)
		{
			this.focus = -1;
		}
		else
		{
			this.focus = from is { } source ? visible.MinBy(i => Math.Abs(this.OnScreen(this.targets[i]).Center.Y - source.Center.Y)) : visible[0];
		}
		return this.focus >= 0 || this.scrollBar.IsNeeded;
	}

	/// <summary>Moves the controller to the next target in the game's direction, or scrolls by a row towards it.</summary>
	/// <returns>Whether it moved or scrolled.</returns>
	public bool MoveFocus(int direction)
	{
		if (direction is 1 or 3)
		{
			int next = this.focus + (direction == 1 ? 1 : -1);
			if (this.focus < 0 || next < 0 || next >= this.targets.Count || this.targets[next].Row != this.targets[this.focus].Row)
			{
				return false;
			}
			this.SetFocus(next);
			return true;
		}

		bool down = direction == 2;
		int fromRow = this.focus >= 0 ? this.targets[this.focus].Row : this.FirstVisibleRow();
		int x = this.focus >= 0 ? this.targets[this.focus].Bounds.Center.X : this.content.Center.X;
		IEnumerable<int> rowsAhead = this.targets.Select(target => target.Row).Where(row => down ? row > fromRow : row < fromRow);
		if (rowsAhead.Any())
		{
			int row = down ? rowsAhead.Min() : rowsAhead.Max();
			if (this.IsVisible(row))
			{
				this.SetFocus(Enumerable.Range(0, this.targets.Count).Where(i => this.targets[i].Row == row).MinBy(i => Math.Abs(this.targets[i].Bounds.Center.X - x)));
				return true;
			}
		}

		// Text between targets scrolls by row so it can be read on the way
		int before = this.scrollBar.Offset;
		this.scrollBar.Offset = down
			? this.rowTops.Where(top => top > before).DefaultIfEmpty(before).Min()
			: this.rowTops.Where(top => top < before).DefaultIfEmpty(before).Max();
		if (this.scrollBar.Offset == before)
		{
			return false;
		}
		Game1.playSound("shiny4");
		this.KeepFocusVisible();
		return true;
	}

	/// <summary>Moves the controller onto a target in view after scrolling, or onto none if there isn't one.</summary>
	/// <returns>Whether there's still anything to focus.</returns>
	public bool KeepFocusVisible()
	{
		if (this.focus < 0 || !this.IsVisible(this.targets[this.focus].Row))
		{
			List<int> visible = this.VisibleTargets();
			bool scrolledPast = this.focus >= 0 && this.rowTops[this.targets[this.focus].Row] < this.scrollBar.Offset;
			this.focus = visible.Count == 0 ? -1 : this.focus < 0 || scrolledPast ? visible[0] : visible[^1];
		}
		return this.focus >= 0 || this.scrollBar.IsNeeded;
	}

	public void Update()
	{
		if (this.shown is not null && this.catalog.Revision != this.shownRevision)
		{
			this.Rebuild();
		}
	}

	public bool Contains(Point point)
	{
		return this.bounds.Contains(point);
	}

	public void Scroll(int lines)
	{
		this.scrollBar.Offset += lines * DrawHelper.LineHeight;
	}

	public void Click(Point point)
	{
		if (this.scrollBar.Click(point, DrawHelper.LineHeight * 3) || !this.content.Contains(point))
		{
			return;
		}
		foreach ((DetailRow row, Rectangle area) in this.VisibleRows())
		{
			if (row.Click(area, point))
			{
				return;
			}
		}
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
		if (!this.content.Contains(mouse))
		{
			return null;
		}
		foreach ((DetailRow row, Rectangle area) in this.VisibleRows())
		{
			if (row.HoverText(area, mouse) is { } text)
			{
				return text;
			}
		}
		return null;
	}

	public void Draw(SpriteBatch b, Point mouse)
	{
		DrawHelper.Box(b, Sprites.Cursors.Card, this.bounds, Color.White);

		// Rows at the edges are cut off like the list's cards, with some room for text that sticks out of its row
		Rectangle scissor = b.GraphicsDevice.ScissorRectangle;
		Rectangle clip = this.content;
		clip.Inflate(8, 8);
		b.End();
		b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, Utility.ScissorEnabled);
		b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(clip, b.GraphicsDevice.Viewport.Bounds);
		Point rowMouse = this.content.Contains(mouse) ? mouse : new Point(-1, -1);
		foreach ((DetailRow row, Rectangle area) in this.VisibleRows())
		{
			row.Draw(b, area, rowMouse);
		}
		b.End();
		b.GraphicsDevice.ScissorRectangle = scissor;
		b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

		this.scrollBar.Draw(b);
	}

	private IEnumerable<(DetailRow Row, Rectangle Area)> VisibleRows()
	{
		for (int i = 0; i < this.rows.Count; i++)
		{
			int y = this.content.Y + this.rowTops[i] - this.scrollBar.Offset;
			if (y >= this.content.Bottom)
			{
				yield break;
			}
			if (y + this.rows[i].Height > this.content.Y)
			{
				yield return (this.rows[i], new Rectangle(this.content.X, y, this.content.Width, this.rows[i].Height));
			}
		}
	}

	private void Rebuild()
	{
		Rectangle? focused = this.focus >= 0 ? this.targets[this.focus].Bounds : null;
		this.shownRevision = this.catalog.Revision;

		// The text only makes room for the scroll bar when it needs one
		this.Layout(withScrollBar: false);
		if (this.rowTops[^1] > this.content.Height)
		{
			this.Layout(withScrollBar: true);
		}

		// Rows move when an update check finishes, so the controller stays on the closest target
		this.focus = focused is { } old && this.targets.Count > 0
			? Enumerable.Range(0, this.targets.Count).MinBy(i => DistanceSquared(this.targets[i].Bounds.Center, old.Center))
			: -1;

		this.scrollBar.Total = this.rowTops[^1];
		this.scrollBar.Visible = this.content.Height;
		this.scrollBar.Offset = this.scrollBar.Offset;
	}

	private void Layout(bool withScrollBar)
	{
		int scrollBarWidth = withScrollBar ? ScrollBar.Width + 12 : 0;
		this.content = new Rectangle(this.bounds.X + Padding, this.bounds.Y + Padding, this.bounds.Width - Padding * 2 - scrollBarWidth, this.bounds.Height - Padding * 2);
		this.rows = this.content.Width <= 0
			? new List<DetailRow>()
			: this.shown switch
			{
				ModItem item => this.BuildRows(item.Mod, this.content.Width),
				GroupItem item => this.BuildRows(item.Group, this.content.Width),
				_ => new List<DetailRow>(),
			};

		this.rowTops = new int[this.rows.Count + 1];
		this.targets.Clear();
		for (int i = 0; i < this.rows.Count; i++)
		{
			int row = i;
			this.rowTops[row + 1] = this.rowTops[row] + this.rows[row].Height;
			Rectangle area = new(this.content.X, this.rowTops[row], this.content.Width, this.rows[row].Height);
			this.targets.AddRange(this.rows[row].ControllerTargets(area).Select(target => new Target(row, target)));
		}
	}

	// Whole rows only, since the controller can't use a half hidden button
	private bool IsVisible(int row)
	{
		int offset = this.scrollBar.Offset;
		return this.rowTops[row] >= offset && this.rowTops[row + 1] - offset <= this.content.Height;
	}

	private int FirstVisibleRow()
	{
		int row = 0;
		while (row < this.rows.Count && this.rowTops[row] < this.scrollBar.Offset)
		{
			row++;
		}
		return row;
	}

	private List<int> VisibleTargets()
	{
		return Enumerable.Range(0, this.targets.Count).Where(i => this.IsVisible(this.targets[i].Row)).ToList();
	}

	private Rectangle OnScreen(Target target)
	{
		return target.Bounds with { Y = target.Bounds.Y - this.scrollBar.Offset + this.content.Y };
	}

	private void SetFocus(int target)
	{
		if (target != this.focus)
		{
			Game1.playSound("shiny4");
			this.focus = target;
		}
	}

	private static int DistanceSquared(Point a, Point b)
	{
		int x = a.X - b.X;
		int y = a.Y - b.Y;
		return x * x + y * y;
	}

	private List<DetailRow> BuildRows(InstalledMod mod, int width)
	{
		RowIconButton? config = this.hasConfig(mod) ? new RowIconButton(Sprites.Cursors2.Configure, I18n.Details_Config(), () => this.openConfig(mod)) : null;
		// The header already ends with some padding
		HeaderRow header = new((b, area) => this.icons.Draw(b, mod, area), mod.Name, this.KindIcon(mod), mod.Version, mod.Author, width, config);
		List<DetailRow> rows = new() { header, new SpacerRow(SectionGap - 8) };

		if (this.StatusRow(mod.Update, width) is { } status)
		{
			rows.Add(status);
			rows.Add(new SpacerRow(SectionGap));
		}

		bool hasDescription = !string.IsNullOrWhiteSpace(mod.Description);
		foreach (string line in DrawHelper.Wrap(hasDescription ? mod.Description.Trim() : I18n.Details_NoDescription(), width))
		{
			rows.Add(new TextRow(line, muted: !hasDescription));
		}

		IReadOnlyList<ModLink> links = LinkResolver.GetLinks(mod);
		if (links.Count > 0)
		{
			rows.Add(new HeadingRow(I18n.Details_Links()));
			rows.AddRange(ButtonsRow.Flow(links.Select(link => new RowButton(link.Label, () => Open(link.Url), link.Url)), width));
		}

		ApiMetadata? metadata = mod.Update.Metadata;
		if (metadata?.CompatibilityStatus is { } compatibility && !compatibility.Equals("Ok", StringComparison.OrdinalIgnoreCase))
		{
			rows.Add(new HeadingRow(I18n.Details_Compatibility()));
			rows.AddRange(DrawHelper.Wrap(CompatibilityLabel(compatibility), width).Select(line => new TextRow(line)));
			if (!string.IsNullOrWhiteSpace(metadata.CompatibilitySummary))
			{
				string summary = WebUtility.HtmlDecode(HtmlTag.Replace(metadata.CompatibilitySummary, "")).Trim();
				rows.AddRange(RichTextRow.Flow(Markdown.Parse(summary), width, Open));
			}
		}

		if (mod.ContentPackFor is not null || mod.Dependencies.Count > 0)
		{
			rows.Add(new HeadingRow(I18n.Details_Requires()));
			if (mod.ContentPackFor is { } framework)
			{
				InstalledMod? target = this.catalog.Find(framework);
				rows.Add(new ModRefRow(target?.Name ?? framework, "", target, this.select, width, new RowIcon(Sprites.Icons.Framework, I18n.Details_Framework())));
			}
			foreach (ModDependency dependency in mod.Dependencies)
			{
				InstalledMod? target = this.catalog.Find(dependency.UniqueId);
				RowIcon? optional = dependency.IsRequired ? null : new RowIcon(Sprites.Icons.Optional, I18n.Details_Optional());
				string note = dependency.MinimumVersion is { } version ? I18n.Details_MinVersion(version) : "";
				rows.Add(new ModRefRow(target?.Name ?? dependency.UniqueId, note, target, this.select, width, optional));
			}
		}

		List<InstalledMod> packs = this.catalog.ContentPacksFor(mod).ToList();
		if (packs.Count > 0)
		{
			rows.Add(new HeadingRow(I18n.Details_ContentPacks()));
			rows.AddRange(packs.Select(pack => new ModRefRow(pack.Name, pack.Version, pack, this.select, width)));
		}

		rows.Add(new HeadingRow(I18n.Details_Info()));
		this.AddInfoRows(rows, mod, width);

		IReadOnlyList<string> problems = ProblemFinder.Find(mod, this.catalog);
		if (problems.Count > 0)
		{
			rows.Add(new HeadingRow(I18n.Details_Problems()));
			foreach (string problem in problems)
			{
				rows.AddRange(DrawHelper.Wrap("• " + problem, width).Select(line => new TextRow(line, muted: true)));
			}
		}

		rows.Add(new SpacerRow(8));
		return rows;
	}

	private List<DetailRow> BuildRows(ModGroup group, int width)
	{
		string[] authors = group.Mods.Select(mod => mod.Author).Where(author => !string.IsNullOrWhiteSpace(author)).Distinct().ToArray();
		HeaderRow header = new((b, area) => this.icons.DrawGroup(b, group, area), group.Name, null, I18n.Group_Count(group.Mods.Count), authors.Length == 1 ? authors[0] : null, width);
		List<DetailRow> rows = new() { header, new SpacerRow(SectionGap - 8) };

		UpdateState state = UpdateSummary.ForGroup(group.Mods);
		if (StatusIcons.GroupText(state) is { } text)
		{
			rows.Add(new StatusRow(state, text, width, state == UpdateState.UpdateAvailable ? DrawHelper.UpdateTint : null));
		}

		rows.Add(new HeadingRow(I18n.Group_Mods()));
		rows.AddRange(group.Mods.Select(mod => new ModRefRow(mod.Name, mod.Version, mod, this.select, width)));
		rows.Add(new SpacerRow(8));
		return rows;
	}

	private DetailRow? StatusRow(UpdateCheck update, int width)
	{
		if (StatusIcons.Text(update) is not { } text)
		{
			return null;
		}
		return update.State switch
		{
			UpdateState.UpdateAvailable => new StatusRow(
				update.State,
				text,
				width,
				DrawHelper.UpdateTint,
				update.UpdateUrl is { } url ? new RowButton(I18n.Status_Download(), () => Open(url), url) : null
			),
			_ => new StatusRow(update.State, text, width),
		};
	}

	private void AddInfoRows(List<DetailRow> rows, InstalledMod mod, int width)
	{
		List<(string Label, string Value)> info = new() { (I18n.Details_UniqueId(), mod.UniqueId) };
		if (mod.MinimumApiVersion is { } minimumApi)
		{
			info.Add((I18n.Details_MinSmapi(), minimumApi));
		}
		if (mod.UpdateKeys.Length > 0)
		{
			info.Add((I18n.Details_UpdateKeys(), string.Join(", ", mod.UpdateKeys)));
		}

		int labelWidth = info.Max(item => DrawHelper.Measure(item.Label)) + 24;
		foreach ((string label, string value) in info)
		{
			bool first = true;
			foreach (string line in DrawHelper.Wrap(value, width - labelWidth))
			{
				rows.Add(new InfoRow(first ? label : "", line, labelWidth));
				first = false;
			}
		}
	}

	private RowIcon? KindIcon(InstalledMod mod)
	{
		switch (mod.Kind)
		{
			case ModKind.Code:
				return new RowIcon(Sprites.Icons.CodeMod, I18n.Details_KindCode());

			case ModKind.ContentPack when mod.ContentPackFor is { } framework:
				string name = this.catalog.Find(framework)?.Name ?? framework;
				Rectangle source = Sprites.Icons.ContentPackFor.TryGetValue(framework, out Rectangle bag) ? bag : Sprites.Icons.ContentPack;
				return new RowIcon(source, I18n.Details_KindContentPackFor(name));

			case ModKind.ContentPack:
				return new RowIcon(Sprites.Icons.ContentPack, I18n.Details_KindContentPack());

			default:
				return null;
		}
	}

	private static string CompatibilityLabel(string status)
	{
		return status.ToLowerInvariant() switch
		{
			"optional" => I18n.Compat_Optional(),
			"unofficial" => I18n.Compat_Unofficial(),
			"workaround" => I18n.Compat_Workaround(),
			"broken" => I18n.Compat_Broken(),
			"abandoned" => I18n.Compat_Abandoned(),
			"obsolete" => I18n.Compat_Obsolete(),
			_ => status,
		};
	}

	private static void Open(string target)
	{
		Game1.playSound(Shell.Open(target) ? "bigSelect" : "cancel");
	}

	/// <param name="Bounds">Relative to the top of the first row, not the scroll offset.</param>
	private readonly record struct Target(int Row, Rectangle Bounds);
}
