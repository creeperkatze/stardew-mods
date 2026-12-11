using System;
using System.Collections.Generic;
using YetAnotherModMenu.Framework.Updates.WebApi;

namespace YetAnotherModMenu.Framework.Updates;

internal sealed class UpdateCheck
{
	public static readonly UpdateCheck None = new(UpdateState.None);
	public static readonly UpdateCheck Disabled = new(UpdateState.Disabled);
	public static readonly UpdateCheck Checking = new(UpdateState.Checking);

	public UpdateCheck(
		UpdateState state,
		string? newVersion = null,
		string? updateUrl = null,
		IReadOnlyList<string>? errors = null,
		ApiMetadata? metadata = null
	)
	{
		this.State = state;
		this.NewVersion = newVersion;
		this.UpdateUrl = updateUrl;
		this.Errors = errors ?? Array.Empty<string>();
		this.Metadata = metadata;
	}

	public UpdateState State { get; }

	public string? NewVersion { get; }

	public string? UpdateUrl { get; }

	public IReadOnlyList<string> Errors { get; }

	public ApiMetadata? Metadata { get; }
}
