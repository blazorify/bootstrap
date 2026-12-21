using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// Pagination in a real browser, where focus and links can be seen to work.
/// </summary>
public sealed class PaginationTest : IClassFixture<BrowserHost>, IAsyncLifetime {
	private readonly BrowserHost host;
	private readonly List<String> errors = [];
	private IBrowserContext context = null!;
	private IPage page = null!;

	public PaginationTest(BrowserHost host) {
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

		await this.page.GotoAsync($"{this.host.Address}/pagination");
		await this.page.Locator("#ready").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
	}

	public async Task DisposeAsync() {
		await this.context.DisposeAsync();

		Assert.Empty(this.errors);
	}

	/// <summary>
	/// The page that was chosen by keyboard keeps the focus as the numbers shift around it. Reused buttons would
	/// leave the focus on the next number, so a second Enter would move on by itself.
	/// </summary>
	[Fact]
	public async Task AChosenPage_KeepsTheFocus() {
		await this.page.Locator("#bound .page-link", new PageLocatorOptions { HasTextString = "11" }).FocusAsync();
		await this.page.Keyboard.PressAsync("Enter");

		await Assertions.Expect(this.page.Locator("#number")).ToHaveTextAsync("11");
		await Assertions.Expect(this.page.Locator("#bound .active .page-link")).ToHaveTextAsync("11");
		await Assertions.Expect(this.page.Locator("#bound .active .page-link")).ToBeFocusedAsync();
	}

	/// <summary>
	/// An item with an address is a real link; a disabled one goes nowhere.
	/// </summary>
	[Fact]
	public async Task AWrittenItem_LeadsToItsAddress() {
		await this.page.Locator("#written .page-link").Nth(2).DispatchEventAsync("click");
		await this.page.WaitForTimeoutAsync(300);
		await Assertions.Expect(this.page).ToHaveURLAsync($"{this.host.Address}/pagination");

		await this.page.Locator("#written .page-link").Nth(1).ClickAsync();

		await Assertions.Expect(this.page).ToHaveURLAsync($"{this.host.Address}/pagination?page=2");
	}
}
