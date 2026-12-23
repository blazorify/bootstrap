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

	/// <summary>
	/// On a phone the list fits the card it sits in, with the next arrow whole, wherever in the list the visitor is.
	/// Page 10 of 20 ran past the edge and its next arrow was cut off.
	/// </summary>
	[Theory]
	[InlineData("of-20-10")]
	[InlineData("of-20-18")]
	[InlineData("of-200-100")]
	[InlineData("of-200-198")]
	[InlineData("large")]
	public async Task OnAPhone_TheListFitsItsBox(String list) {
		await this.page.SetViewportSizeAsync(390, 844);

		var box = (await this.page.Locator($"#{list}").BoundingBoxAsync())!;
		var next = (await this.page.Locator($"#{list} [aria-label=Next]").BoundingBoxAsync())!;

		Assert.True(next.X + next.Width <= box.X + box.Width, $"next ends at {next.X + next.Width}, its box at {box.X + box.Width}");
	}

	/// <summary>
	/// A wide screen shows the neighbours of the current page; a phone leaves them out and keeps the current page.
	/// </summary>
	[Theory]
	[InlineData(390, "« 1 … 10 … 20 »")]
	[InlineData(1280, "« 1 … 9 10 11 … 20 »")]
	public async Task TheWidth_DecidesWhichPagesShow(Int32 width, String expected) {
		await this.page.SetViewportSizeAsync(width, 844);

		var shown = await this.page.Locator("#of-20-10 .page-link").EvaluateAllAsync<String[]>(
			"links => links.filter(link => link.offsetWidth > 0).map(link => link.textContent.trim())"
		);

		Assert.Equal(expected, String.Join(" ", shown));
	}

	/// <summary>
	/// A large list keeps its size on a wide screen and is drawn at the normal one on a phone, where its next arrow
	/// was cut off.
	/// </summary>
	[Theory]
	[InlineData(390, "12px", "16px")]
	[InlineData(575, "12px", "16px")]
	[InlineData(576, "24px", "20px")]
	[InlineData(1280, "24px", "20px")]
	public async Task ALargeList_IsLargeOnlyOnAWideScreen(Int32 width, String padding, String fontSize) {
		await this.page.SetViewportSizeAsync(width, 844);

		var link = this.page.Locator("#large .active .page-link");

		await Assertions.Expect(link).ToHaveCSSAsync("padding-left", padding);
		await Assertions.Expect(link).ToHaveCSSAsync("font-size", fontSize);
	}
}
