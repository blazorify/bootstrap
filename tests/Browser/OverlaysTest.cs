using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// Dropdowns and modals in a real browser, on a page that has no script tag of ours.
/// </summary>
public sealed class OverlaysTest : IClassFixture<BrowserHost>, IAsyncLifetime {
	private readonly BrowserHost host;
	private readonly List<String> errors = [];
	private IBrowserContext context = null!;
	private IPage page = null!;

	public OverlaysTest(BrowserHost host) {
		this.host = host;
	}

	public async Task InitializeAsync() {
		this.context = await this.host.Browser.NewContextAsync();
		this.page = await this.context.NewPageAsync();
		this.page.Console += (_, message) => {
			if (message.Type == "error") {
				this.errors.Add(message.Text);
			}
		};

		await this.page.GotoAsync($"{this.host.Address}/overlays");
		await this.page.Locator("#ready").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
	}

	public async Task DisposeAsync() {
		await this.context.DisposeAsync();

		Assert.Empty(this.errors);
	}

	/// <summary>
	/// A dropdown opens and closes after a pick without the page adding /_blazorify/bootstrap/scripts.js.
	/// It threw "Could not find 'Blazorify.onClickInside'" until a script tag was added by hand.
	/// </summary>
	[Fact]
	public async Task ADropdown_WorksWithoutAScriptTag() {
		await this.page.Locator("#menu .dropdown-toggle").ClickAsync();
		await Assertions.Expect(this.page.Locator("#menu .dropdown-menu")).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bshow\b"));

		await this.page.Locator("#menu .dropdown-item").ClickAsync();

		await Assertions.Expect(this.page.Locator("#picked")).ToHaveTextAsync("1");
		await Assertions.Expect(this.page.Locator("#menu .dropdown-menu")).Not.ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bshow\b"));
	}

	/// <summary>
	/// A modal shown from code covers the page with a backdrop and stops it scrolling until it is hidden.
	/// </summary>
	[Fact]
	public async Task AModal_LocksThePageWhileShown() {
		await this.page.Locator("#show").ClickAsync();

		await Assertions.Expect(this.page.Locator(".modal-backdrop")).ToBeVisibleAsync();
		await Assertions.Expect(this.page.Locator("body")).ToHaveCSSAsync("overflow", "hidden");

		await this.page.Locator("#hide").ClickAsync();

		await Assertions.Expect(this.page.Locator(".modal-backdrop")).ToHaveCountAsync(0);
		await Assertions.Expect(this.page.Locator("body")).ToHaveCSSAsync("overflow", "visible");
	}
}
