using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// A Blazor Server app holding the components under test, and a headless Chrome to use them.
/// </summary>
public sealed class BrowserHost : IAsyncLifetime {
	private WebApplication app = null!;
	private IPlaywright playwright = null!;

	public IBrowser Browser { get; private set; } = null!;

	public String Address { get; private set; } = String.Empty;

	public async Task InitializeAsync() {
		var builder = WebApplication.CreateBuilder(new WebApplicationOptions {
			ApplicationName = typeof(BrowserHost).Assembly.GetName().Name,
			ContentRootPath = AppContext.BaseDirectory,
			EnvironmentName = "Development",
		});

		builder.WebHost.UseUrls("http://127.0.0.1:0");
		builder.Services.AddRazorComponents().AddInteractiveServerComponents();
		builder.Services.AddBlazorify();

		this.app = builder.Build();
		this.app.UseBlazorify();
		this.app.UseAntiforgery();
		this.app.MapStaticAssets();
		this.app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

		await this.app.StartAsync();

		this.Address = this.app.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses.First();
		this.playwright = await Playwright.CreateAsync();
		// Chrome by default; BLAZORIFY_ENGINE=webkit runs the same tests in WebKit, which is where Safari's quirks show.
		this.Browser = Environment.GetEnvironmentVariable("BLAZORIFY_ENGINE") == "webkit"
			? await this.playwright.Webkit.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true })
			: await this.playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "chrome", Headless = true });
	}

	public async Task DisposeAsync() {
		await this.Browser.DisposeAsync();
		this.playwright.Dispose();
		await this.app.DisposeAsync();
	}
}
