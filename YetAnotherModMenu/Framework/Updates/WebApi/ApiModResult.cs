namespace YetAnotherModMenu.Framework.Updates.WebApi;

internal sealed class ApiModResult
{
	public string Id { get; set; } = "";

	public ApiRelease? SuggestedUpdate { get; set; }

	public ApiMetadata? Metadata { get; set; }

	public string[]? Errors { get; set; }
}
