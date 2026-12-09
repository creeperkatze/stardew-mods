using System;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using StardewModdingAPI;

namespace YetAnotherModMenu.Framework;

/// <summary>The client for every web request, which names this mod to the sites it asks.</summary>
internal static class Http
{
	public static HttpClient Client { get; private set; } = null!;

	public static void Init(IManifest manifest, IMonitor monitor)
	{
		Client = new HttpClient(new LoggingHandler(monitor)) { Timeout = TimeSpan.FromSeconds(30) };
		Client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("YetAnotherModMenu", manifest.Version.ToString()));
	}

	// Shows each request in the console when verbose logging is on for this mod
	private sealed class LoggingHandler : DelegatingHandler
	{
		private readonly IMonitor monitor;

		public LoggingHandler(IMonitor monitor)
			: base(new HttpClientHandler())
		{
			this.monitor = monitor;
		}

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			if (!this.monitor.IsVerbose)
			{
				return await base.SendAsync(request, cancellationToken);
			}

			// The verbose log only goes to the log file, which is easy to miss while working on the mod
			Stopwatch timer = Stopwatch.StartNew();
			try
			{
				HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
				this.monitor.Log($"{request.Method} {request.RequestUri}: {(int)response.StatusCode} {response.ReasonPhrase} in {timer.ElapsedMilliseconds} ms", LogLevel.Debug);
				return response;
			}
			catch (Exception ex)
			{
				this.monitor.Log($"{request.Method} {request.RequestUri}: failed after {timer.ElapsedMilliseconds} ms, {ex.Message}", LogLevel.Debug);
				throw;
			}
		}
	}
}
