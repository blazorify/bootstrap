using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Loader;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// The first requests for a theme's stylesheet, on a site that has just started.
/// </summary>
public sealed class ThemeEndpointTest {
	/// <summary>
	/// Visitors who arrive together on a site that has just started all get the whole stylesheet, and so does the
	/// next one. Some got a 500 or an empty stylesheet, and the site could keep answering that until it restarted.
	/// </summary>
	[Fact]
	public async Task FirstRequests_AllGetTheWholeStylesheet() {
		for (var start = 0; start < 5; start++) {
			var theme = $"full-{Guid.NewGuid():N}";

			await using var site = await this.Start((theme, this.ColdTheme("Full")));
			using var client = this.ClientOf(site);

			var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => this.Get(client, theme)));

			Assert.All(answers, this.AssertWhole);
			this.AssertWhole(await this.Get(client, theme));
		}
	}

	/// <summary>
	/// A theme that could not be prepared is tried again on the next request.
	/// </summary>
	[Fact]
	public async Task AFailedAttempt_IsTriedAgain() {
		var name = $"failing-{Guid.NewGuid():N}";
		var theme = this.ColdTheme("Missing");

		await using var site = await this.Start((name, theme));
		using var client = this.ClientOf(site);

		var failed = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => this.Get(client, name)));

		Assert.All(failed, answer => Assert.Equal(HttpStatusCode.InternalServerError, answer.Status));

		theme.Namespace = this.NamespaceOf("Full");

		this.AssertWhole(await this.Get(client, name));
	}

	/// <summary>
	/// An empty stylesheet is an error, not something to keep. It was served as a good one until the site restarted.
	/// </summary>
	[Fact]
	public async Task AnEmptyStylesheet_IsNotKept() {
		var name = $"empty-{Guid.NewGuid():N}";
		var theme = this.ColdTheme("Empty");

		await using var site = await this.Start((name, theme));
		using var client = this.ClientOf(site);

		Assert.Equal(HttpStatusCode.InternalServerError, (await this.Get(client, name)).Status);

		theme.Namespace = this.NamespaceOf("Full");

		this.AssertWhole(await this.Get(client, name));
	}

	/// <summary>
	/// A theme that takes long to compile does not hold up another one.
	/// </summary>
	[Fact]
	public async Task ASlowTheme_DoesNotHoldUpAnother() {
		var slow = $"slow-{Guid.NewGuid():N}";
		var full = $"full-{Guid.NewGuid():N}";

		await using var site = await this.Start((slow, this.ColdTheme("Slow")), (full, this.ColdTheme("Full")));
		using var client = this.ClientOf(site);

		var slowAnswer = this.Get(client, slow);

		// Long enough for the slow one to have started.
		await Task.Delay(200);

		this.AssertWhole(await this.Get(client, full));
		Assert.False(slowAnswer.IsCompleted, "the slow theme was done first, so this shows nothing");
		Assert.Contains(".slow", (await slowAnswer).Body);
	}

	private void AssertWhole((HttpStatusCode Status, String Body) answer) {
		Assert.True(answer.Status == HttpStatusCode.OK, $"{answer.Status}: {answer.Body}");
		Assert.True(answer.Body.Length > 200_000, $"only {answer.Body.Length} characters");
		Assert.Contains(".visually-hidden", answer.Body);
	}

	// Loaded again each time, so nothing about it is known yet, as in a process that has just started.
	private BootstrapThemeOptions ColdTheme(String theme) {
		return new BootstrapThemeOptions {
			Assembly = new AssemblyLoadContext(theme).LoadFromAssemblyPath(typeof(ThemeEndpointTest).Assembly.Location),
			Namespace = this.NamespaceOf(theme),
		};
	}

	private String NamespaceOf(String theme) {
		return $"Blazorify.Bootstrap.Tests.Browser.Themes.{theme}";
	}

	private async Task<WebApplication> Start(params (String Name, BootstrapThemeOptions Theme)[] themes) {
		var builder = WebApplication.CreateBuilder();

		builder.WebHost.UseUrls("http://127.0.0.1:0");
		builder.Services.AddBlazorify(options => {
			foreach (var (name, theme) in themes) {
				options.Themes.Add(name, theme);
			}
		});

		var site = builder.Build();

		site.UseBlazorify();

		await site.StartAsync();

		return site;
	}

	private HttpClient ClientOf(WebApplication site) {
		var addresses = site.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;

		return new HttpClient { BaseAddress = new Uri(addresses.First()) };
	}

	private async Task<(HttpStatusCode Status, String Body)> Get(HttpClient client, String theme) {
		using var response = await client.GetAsync($"/_blazorify/bootstrap/{theme}.css");

		return (response.StatusCode, await response.Content.ReadAsStringAsync());
	}
}
