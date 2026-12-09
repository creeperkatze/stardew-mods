using System;
using System.Diagnostics;

namespace YetAnotherModMenu.Framework;

internal static class Shell
{
	/// <summary>Opens a URL in the browser or a folder in the file manager.</summary>
	public static bool Open(string target)
	{
		try
		{
			Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
