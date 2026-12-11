using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace YetAnotherModMenu.Framework.Text;

/// <summary>Reads the bits of Markdown used in the SMAPI web API's compatibility notes.</summary>
internal static class Markdown
{
	private static readonly Regex Link = new(@"\[(?<text>[^\]]+)\]\((?<url>[^)\s]+)\)|(?<url>https?://[^\s)]*[^\s).,;:!?])");
	private static readonly Regex Formatting = new(@"\*\*|__|`");

	public static IReadOnlyList<TextSpan> Parse(string text)
	{
		text = text.Replace("\r", "").Replace('\n', ' ');
		List<TextSpan> spans = new();
		int end = 0;
		foreach (Match match in Link.Matches(text))
		{
			if (match.Index > end)
			{
				spans.Add(new TextSpan(StripFormatting(text[end..match.Index])));
			}
			string url = match.Groups["url"].Value;
			spans.Add(new TextSpan(StripFormatting(match.Groups["text"].Success ? match.Groups["text"].Value : url), url));
			end = match.Index + match.Length;
		}
		if (end < text.Length)
		{
			spans.Add(new TextSpan(StripFormatting(text[end..])));
		}
		return spans;
	}

	private static string StripFormatting(string text)
	{
		return Formatting.Replace(text, "");
	}
}
