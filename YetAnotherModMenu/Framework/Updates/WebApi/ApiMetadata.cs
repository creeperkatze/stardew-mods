namespace YetAnotherModMenu.Framework.Updates.WebApi;

internal sealed class ApiMetadata
{
	public int? NexusId { get; set; }

	public int? CurseForgeId { get; set; }

	public int? ModDropId { get; set; }

	public string? GitHubRepo { get; set; }

	public string? CustomSourceUrl { get; set; }

	public string? CustomUrl { get; set; }

	public ApiRelease? Main { get; set; }

	public ApiRelease? Unofficial { get; set; }

	public string? CompatibilityStatus { get; set; }

	public string? CompatibilitySummary { get; set; }
}
