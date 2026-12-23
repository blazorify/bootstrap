using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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
	/// Tab passes over a disabled toggle, so Enter cannot open its menu. Its style stopped the mouse only, and the
	/// keyboard reached it and opened the menu.
	/// </summary>
	[Fact]
	public async Task ADisabledDropdown_IsPassedOverByTheKeyboard() {
		var toggle = this.page.Locator("#disabled .dropdown-toggle");

		await Assertions.Expect(toggle).ToBeDisabledAsync();

		// The toggle before the disabled one; the next Tab stop after it is the button that shows the modal.
		await this.page.Locator("#start .dropdown-toggle").FocusAsync();
		await this.page.Keyboard.PressAsync("Tab");

		await Assertions.Expect(this.page.Locator("#show")).ToBeFocusedAsync();
		await Assertions.Expect(this.page.Locator("#disabled .dropdown-menu")).ToBeHiddenAsync();
	}

	/// <summary>
	/// Escape closes an open menu while its toggle has the focus, and leaves the focus there. Nothing happened,
	/// because browsers raise no keypress for Escape.
	/// </summary>
	[Fact]
	public async Task ADropdown_ClosesOnEscape() {
		var toggle = this.page.Locator("#menu .dropdown-toggle");

		await toggle.ClickAsync();
		await Assertions.Expect(this.page.Locator("#menu .dropdown-menu")).ToBeVisibleAsync();

		await this.page.Keyboard.PressAsync("Escape");

		await Assertions.Expect(this.page.Locator("#menu .dropdown-menu")).ToBeHiddenAsync();
		await Assertions.Expect(toggle).ToBeFocusedAsync();
	}

	/// <summary>
	/// Escape closes an open menu while one of its items has the focus, and gives the focus back to the toggle,
	/// so the keyboard carries on from there. The items are beside the toggle, which never hears their keys.
	/// </summary>
	[Fact]
	public async Task ADropdown_ClosesOnEscapeFromAnItem() {
		var toggle = this.page.Locator("#grouped .dropdown-toggle");
		var item = this.page.Locator("#grouped .dropdown-item");

		await toggle.ClickAsync();
		await Assertions.Expect(item).ToBeVisibleAsync();
		await item.FocusAsync();
		await Assertions.Expect(item).ToBeFocusedAsync();

		await this.page.Keyboard.PressAsync("Escape");

		await Assertions.Expect(this.page.Locator("#grouped .dropdown-menu")).ToBeHiddenAsync();
		await Assertions.Expect(toggle).ToBeFocusedAsync();
	}

	/// <summary>
	/// Enter and Space each open the menu with one press and close it with the next. A press handled twice would
	/// leave it as it was.
	/// </summary>
	[Theory]
	[InlineData("Enter")]
	[InlineData("Space")]
	public async Task ADropdown_TogglesOncePerKeyPress(String key) {
		var menu = this.page.Locator("#menu .dropdown-menu");

		await this.page.Locator("#menu .dropdown-toggle").FocusAsync();

		await this.page.Keyboard.PressAsync(key);
		await this.page.WaitForTimeoutAsync(300);
		await Assertions.Expect(menu).ToBeVisibleAsync();

		await this.page.Keyboard.PressAsync(key);
		await this.page.WaitForTimeoutAsync(300);
		await Assertions.Expect(menu).ToBeHiddenAsync();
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
	/// A menu in a button group opens clear of its toggle, on the side its direction class names, as Bootstrap
	/// places it. It opened on top of its own toggle, so a second click landed on the first item.
	/// </summary>
	[Theory]
	[InlineData("#grouped", "down")]
	[InlineData("#up", "up")]
	[InlineData("#end", "end")]
	[InlineData("#start", "start")]
	public async Task AGroupedMenu_OpensClearOfItsToggle(String dropdown, String side) {
		await this.page.Locator($"{dropdown} .dropdown-toggle").ClickAsync();
		await Assertions.Expect(this.page.Locator($"{dropdown} .dropdown-menu")).ToBeVisibleAsync();

		var toggle = (await this.page.Locator($"{dropdown} .dropdown-toggle").BoundingBoxAsync())!;
		var menu = (await this.page.Locator($"{dropdown} .dropdown-menu").BoundingBoxAsync())!;

		switch (side) {
			case "up":
				Assert.True(menu.Y + menu.Height <= toggle.Y, $"menu bottom {menu.Y + menu.Height} is below toggle top {toggle.Y}");
				break;
			case "end":
				Assert.True(menu.X >= toggle.X + toggle.Width, $"menu left {menu.X} is left of toggle right {toggle.X + toggle.Width}");
				break;
			case "start":
				Assert.True(menu.X + menu.Width <= toggle.X, $"menu right {menu.X + menu.Width} is right of toggle left {toggle.X}");
				break;
			default:
				Assert.True(menu.Y >= toggle.Y + toggle.Height, $"menu top {menu.Y} is above toggle bottom {toggle.Y + toggle.Height}");
				break;
		}

		await this.page.Locator($"{dropdown} .dropdown-toggle").ClickAsync();
		await Assertions.Expect(this.page.Locator($"{dropdown} .dropdown-menu")).ToBeHiddenAsync();
	}

	/// <summary>
	/// The header's close button hides the modal completely. Hide left the "show" class on the hidden modal,
	/// because nothing outside the modal rendered again.
	/// </summary>
	[Fact]
	public async Task AModal_ClosedFromItsHeader_IsNoLongerShown() {
		await this.page.Locator("#show").ClickAsync();

		await Assertions.Expect(this.page.Locator(".modal")).ToHaveClassAsync(new Regex(@"\bshow\b"));

		await this.page.Locator(".modal-header .btn-close").ClickAsync();

		await Assertions.Expect(this.page.Locator(".modal")).Not.ToHaveClassAsync(new Regex(@"\bshow\b"));
		await Assertions.Expect(this.page.Locator(".modal")).ToBeHiddenAsync();
	}

	/// <summary>
	/// A click on the backdrop and the Escape key each close a modal shown from code, as in Bootstrap; a click
	/// inside the dialog does not. Neither did anything.
	/// </summary>
	[Fact]
	public async Task AModal_ClosesOnABackdropClickAndOnEscape() {
		await this.page.Locator("#show").ClickAsync();
		await Assertions.Expect(this.page.Locator(".modal")).ToBeVisibleAsync();

		await this.page.Locator(".modal-body").ClickAsync();
		await this.page.WaitForTimeoutAsync(300);
		await Assertions.Expect(this.page.Locator(".modal")).ToBeVisibleAsync();

		await this.page.Mouse.ClickAsync(5, 5);

		await Assertions.Expect(this.page.Locator(".modal")).ToBeHiddenAsync();

		await this.page.Locator("#show").ClickAsync();
		await Assertions.Expect(this.page.Locator(".modal")).ToBeVisibleAsync();

		// The modal takes focus after it renders; a key pressed before that goes to the page, as in Bootstrap.
		await Assertions.Expect(this.page.Locator(".modal")).ToBeFocusedAsync();

		await this.page.Keyboard.PressAsync("Escape");

		await Assertions.Expect(this.page.Locator(".modal")).ToBeHiddenAsync();
	}

	/// <summary>
	/// Escape on an open menu inside a modal closes only the menu, and the next one closes the modal. One press
	/// closed both.
	/// </summary>
	[Theory]
	[InlineData(".dropdown-toggle")]
	[InlineData(".dropdown-item")]
	public async Task AMenuInAModal_ClosesOnEscapeBeforeTheModal(String focused) {
		var modal = this.page.Locator(".modal");
		var menu = modal.Locator(".dropdown-menu");
		var toggle = modal.Locator(".dropdown-toggle");

		await this.page.Locator("#show").ClickAsync();
		await Assertions.Expect(modal).ToBeFocusedAsync();

		await toggle.ClickAsync();
		await Assertions.Expect(menu).ToBeVisibleAsync();
		await modal.Locator(focused).FocusAsync();

		await this.page.Keyboard.PressAsync("Escape");

		await Assertions.Expect(menu).ToBeHiddenAsync();
		await this.page.WaitForTimeoutAsync(300);
		await Assertions.Expect(modal).ToBeVisibleAsync();
		await Assertions.Expect(toggle).ToBeFocusedAsync();

		await this.page.Keyboard.PressAsync("Escape");

		await Assertions.Expect(modal).ToBeHiddenAsync();
	}

	/// <summary>
	/// An offcanvas panel leaves the screen when its own close button is clicked, on a page that does not listen
	/// for it closing. It stayed open.
	/// </summary>
	[Fact]
	public async Task AnOffcanvas_ClosesFromItsOwnButton() {
		await this.page.Locator("#show-panel").ClickAsync();
		await Assertions.Expect(this.page.Locator(".offcanvas")).ToBeInViewportAsync();

		await this.page.Locator(".offcanvas .btn-close").ClickAsync();

		await Assertions.Expect(this.page.Locator(".offcanvas")).Not.ToBeInViewportAsync();
	}
}
