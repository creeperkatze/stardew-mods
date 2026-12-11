using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using YetAnotherModMenu.Framework.Text;

namespace YetAnotherModMenu.Components.Details.Rows;

internal sealed class RichTextRow : DetailRow
{
	private readonly IReadOnlyList<Run> runs;
	private readonly Action<string> open;

	private RichTextRow(IReadOnlyList<Run> runs, Action<string> open)
	{
		this.runs = runs;
		this.open = open;
	}

	public override int Height => DrawHelper.LineHeight;

	public static IEnumerable<RichTextRow> Flow(IEnumerable<TextSpan> spans, int width, Action<string> open)
	{
		List<Run> line = new();
		int x = 0;
		foreach ((string word, string? url, bool spaceBefore) in Words(spans))
		{
			string piece = spaceBefore && line.Count > 0 ? " " + word : word;
			if (line.Count > 0 && x + DrawHelper.Measure(piece) > width)
			{
				yield return new RichTextRow(line, open);
				line = new List<Run>();
				x = 0;
				piece = word;
			}

			// Words longer than a line, like bare links, are split over several lines
			while (DrawHelper.Measure(piece) > width - x && piece.Length > 1)
			{
				int length = DrawHelper.FitLength(piece, width - x);
				line.Add(new Run(piece[..length], url, x, DrawHelper.Measure(piece[..length])));
				yield return new RichTextRow(line, open);
				line = new List<Run>();
				x = 0;
				piece = piece[length..];
			}

			int pieceWidth = DrawHelper.Measure(piece);
			line.Add(new Run(piece, url, x, pieceWidth));
			x += pieceWidth;
		}
		if (line.Count > 0)
		{
			yield return new RichTextRow(line, open);
		}
	}

	public override void Draw(SpriteBatch b, Rectangle area, Point mouse)
	{
		string? hoveredUrl = this.RunAt(area, mouse)?.Url;
		foreach (Run run in this.runs)
		{
			Vector2 position = new(area.X + run.X, area.Y);
			if (run.Url is null)
			{
				DrawHelper.MutedText(b, run.Text, position);
			}
			else
			{
				DrawHelper.Text(b, run.Text, position, run.Url == hoveredUrl ? DrawHelper.LinkHoverColor : DrawHelper.LinkColor);
			}
		}
	}

	public override bool Click(Rectangle area, Point point)
	{
		if (this.RunAt(area, point)?.Url is { } url)
		{
			this.open(url);
			return true;
		}
		return false;
	}

	public override string? HoverText(Rectangle area, Point mouse)
	{
		return this.RunAt(area, mouse)?.Url;
	}

	// Each word is its own run, so the words of one link are joined into one target
	public override IEnumerable<Rectangle> ControllerTargets(Rectangle area)
	{
		Rectangle? link = null;
		string? url = null;
		foreach (Run run in this.runs)
		{
			Rectangle bounds = new(area.X + run.X, area.Y, run.Width, DrawHelper.LineHeight);
			if (link is { } current && run.Url == url)
			{
				link = Rectangle.Union(current, bounds);
				continue;
			}
			if (link is { } done)
			{
				yield return done;
			}
			link = run.Url is null ? null : bounds;
			url = run.Url;
		}
		if (link is { } last)
		{
			yield return last;
		}
	}

	private static IEnumerable<(string Word, string? Url, bool SpaceBefore)> Words(IEnumerable<TextSpan> spans)
	{
		bool space = false;
		foreach (TextSpan span in spans)
		{
			string[] words = span.Text.Split(' ');
			for (int i = 0; i < words.Length; i++)
			{
				space |= i > 0;
				if (words[i].Length > 0)
				{
					yield return (words[i], span.Url, space);
					space = false;
				}
			}
		}
	}

	private Run? RunAt(Rectangle area, Point point)
	{
		foreach (Run run in this.runs)
		{
			if (run.Url is not null && new Rectangle(area.X + run.X, area.Y, run.Width, DrawHelper.LineHeight).Contains(point))
			{
				return run;
			}
		}
		return null;
	}

	private sealed record Run(string Text, string? Url, int X, int Width);
}
