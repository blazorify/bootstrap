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
	/// A second click on the toggle closes its menu, as in Bootstrap. The click closed the menu and then the
	/// toggle flipped it open again, so a menu could only be closed by clicking elsewhere.
	/// </summary>
	[Fact]
	public async Task ADropdown_ClosesOnASecondToggleClick() {
		// A site that loads our script with a tag runs its click listener before Blazor's; that order showed the fault.
		using (var http = new System.Net.Http.HttpClient()) {
			var script = await http.GetStringAsync($"{this.host.Address}/_blazorify/bootstrap/scripts.js");

			await this.context.AddInitScriptAsync(script);
		}

		await this.page.ReloadAsync();
		await this.page.Locator("#ready").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });

		var menu = this.page.Locator("#menu .dropdown-menu");
		var shown = new System.Text.RegularExpressions.Regex(@"\bshow\b");

		await this.page.Locator("#menu .dropdown-toggle").ClickAsync();
		await Assertions.Expect(menu).ToHaveClassAsync(shown);

		await this.page.Locator("#menu .dropdown-toggle").ClickAsync();
		await Assertions.Expect(menu).Not.ToHaveClassAsync(shown);

		// The menu closed for a moment before it reopened, so it is checked again once that would have happened.
		await this.page.WaitForTimeoutAsync(500);
		await Assertions.Expect(menu).Not.ToHaveClassAsync(shown);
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

	/// <summary>
	/// A menu in a button group opens beside its toggle, below it or above it for a dropup, as Bootstrap places
	/// it. It opened on top of its own toggle, so a second click landed on the first item.
	/// </summary>
	[Theory]
	[InlineData("#grouped", false)]
	[InlineData("#up", true)]
	public async Task AGroupedMenu_OpensClearOfItsToggle(String dropdown, Boolean up) {
		await this.page.Locator($"{dropdown} .dropdown-toggle").ClickAsync();
		await Assertions.Expect(this.page.Locator($"{dropdown} .dropdown-menu")).ToBeVisibleAsync();

		var toggle = (await this.page.Locator($"{dropdown} .dropdown-toggle").BoundingBoxAsync())!;
		var menu = (await this.page.Locator($"{dropdown} .dropdown-menu").BoundingBoxAsync())!;

		if (up) {
			Assert.True(menu.Y + menu.Height <= toggle.Y, $"menu bottom {menu.Y + menu.Height} is below toggle top {toggle.Y}");
		} else {
			Assert.True(menu.Y >= toggle.Y + toggle.Height, $"menu top {menu.Y} is above toggle bottom {toggle.Y + toggle.Height}");
		}
	}
}
