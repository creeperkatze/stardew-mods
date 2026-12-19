using System;

namespace TitleScreenFramework.Framework;

/// <summary>Where on the title screen a button goes.</summary>
internal enum Region
{
	Custom,
	BottomLeft,
	BottomRight,
	TopLeft,
	TopRight,
}

internal static class RegionExtensions
{
	public static bool IsTop(this Region region)
	{
		return region is Region.TopLeft or Region.TopRight;
	}

	public static bool IsRight(this Region region)
	{
		return region is Region.BottomRight or Region.TopRight;
	}

	public static bool TryParse(string? name, out Region region)
	{
		return Enum.TryParse(name?.Trim(), ignoreCase: true, out region) && Enum.IsDefined(region);
	}
}
