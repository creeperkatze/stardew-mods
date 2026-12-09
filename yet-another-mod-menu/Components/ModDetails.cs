using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using YetAnotherModMenu.Components.Rows;
using YetAnotherModMenu.Framework;
using YetAnotherModMenu.Framework.WebApi;

namespace YetAnotherModMenu.Components;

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
	private List<DetailRow> rows = new();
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

	public void SetBounds(Rectangle area)
	{
		this.bounds = area;
		this.content = new Rectangle(area.X + Padding, area.Y + Padding, area.Width - Padding * 2 - ScrollBar.Width - 12, area.Height - Padding * 2);
		this.scrollBar.SetBounds(new Rectangle(area.Right - Padding - ScrollBar.Width + 8, area.Y + Padding - 8, ScrollBar.Width, area.Height - Padding * 2 + 16));
		this.Rebuild();
	}

	public void Show(ListItem? item)
	{
		this.shown = item;
		this.scrollBar.Offset = 0;
		this.Rebuild();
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

	public void Scroll(int rowCount)
	{
		this.scrollBar.Offset += rowCount;
	}

	public void Click(Point point)
	{
		if (this.scrollBar.Click(point, 3))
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
		foreach ((DetailRow row, Rectangle area) in this.VisibleRows())
		{
			row.Draw(b, area, mouse);
		}
		this.scrollBar.Draw(b);
	}

	// Rows are only drawn whole, so scrolling moves by rows instead of pixels
	private IEnumerable<(DetailRow Row, Rectangle Area)> VisibleRows()
	{
		int y = this.content.Y;
		for (int i = this.scrollBar.Offset; i < this.rows.Count; i++)
		{
			DetailRow row = this.rows[i];
			if (y + row.Height > this.content.Bottom)
			{
				yield break;
			}
			yield return (row, new Rectangle(this.content.X, y, this.content.Width, row.Height));
			y += row.Height;
		}
	}

	private void Rebuild()
	{
		this.shownRevision = this.catalog.Revision;
		this.rows = this.content.Width <= 0
			? new List<DetailRow>()
			: this.shown switch
			{
				ModItem item => this.BuildRows(item.Mod, this.content.Width),
				GroupItem item => this.BuildRows(item.Group, this.content.Width),
				_ => new List<DetailRow>(),
			};

		int lastStart = this.rows.Count;
		int height = 0;
		while (lastStart > 0 && height + this.rows[lastStart - 1].Height <= this.content.Height)
		{
			lastStart--;
			height += this.rows[lastStart].Height;
		}
		this.scrollBar.Total = this.rows.Count;
		this.scrollBar.Visible = this.rows.Count - lastStart;
		this.scrollBar.Offset = this.scrollBar.Offset;
	}

	private List<DetailRow> BuildRows(InstalledMod mod, int width)
	{
		RowButton? config = this.hasConfig(mod) ? new RowButton(I18n.Details_Config(), () => this.openConfig(mod)) : null;
		// The header already ends with some padding
		string subtitle = $"{I18n.Details_Version(mod.Version)} · {KindLabel(mod.Kind)}";
		HeaderRow header = new((b, area) => this.icons.Draw(b, mod, area), mod.Name, subtitle, mod.Author, width, config);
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
		HeaderRow header = new((b, area) => this.icons.DrawGroup(b, group, area), group.Name, I18n.Group_Count(group.Mods.Count), authors.Length == 1 ? authors[0] : null, width);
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

	private static string KindLabel(ModKind kind)
	{
		return kind switch
		{
			ModKind.Game => I18n.Kind_Game(),
			ModKind.Smapi => I18n.Kind_Smapi(),
			ModKind.ContentPack => I18n.Kind_ContentPack(),
			_ => I18n.Kind_Code(),
		};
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
}
