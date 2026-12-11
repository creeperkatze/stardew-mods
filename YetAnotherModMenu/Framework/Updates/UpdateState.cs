namespace YetAnotherModMenu.Framework.Updates;

internal enum UpdateState
{
	None,
	Disabled,
	Checking,
	NoSources,
	UpToDate,
	UpdateAvailable,
	Failed,
}
