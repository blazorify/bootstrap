using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// Collapsing panels in a real browser, where the slide can be measured frame by frame.
/// </summary>
public sealed class CollapseTest : IClassFixture<BrowserHost>, IAsyncLifetime {
	private readonly BrowserHost host;
	private readonly List<String> errors = [];
	private IBrowserContext context = null!;
	private IPage page = null!;

	public CollapseTest(BrowserHost host) {
		this.host = host;
	}

	public async Task InitializeAsync() {
		await this.Open(ReducedMotion.NoPreference);
	}

	public async Task DisposeAsync() {
		await this.context.DisposeAsync();

		Assert.Empty(this.errors);
	}

	/// <summary>
	/// A panel slides open and shut, as Bootstrap's collapse does, and rests with its own height and classes. It
	/// appeared and disappeared at once.
	/// </summary>
	[Fact]
	public async Task APanel_SlidesOpenAndShut() {
		var opening = await this.Measure("#toggle", "#panel", "offsetHeight");

		Assert.Contains(opening, size => size > 0 && size < 200);
		Assert.Equal(200, opening.Last());
		Assert.Equal(opening.Order(), opening);
		await Assertions.Expect(this.page.Locator("#panel")).ToHaveClassAsync(new Regex(@"^collapse\s+show$"));
		Assert.Equal(String.Empty, await this.page.Locator("#panel").EvaluateAsync<String>("panel => panel.style.height"));

		var closing = await this.Measure("#toggle", "#panel", "offsetHeight");

		Assert.Contains(closing, size => size > 0 && size < 200);
		Assert.Equal(0, closing.Last());
		Assert.Equal(closing.OrderDescending(), closing);
		await Assertions.Expect(this.page.Locator("#panel")).ToHaveClassAsync(new Regex(@"^collapse\s*$"));
	}

	/// <summary>
	/// A panel with Bootstrap's <c>collapse-horizontal</c> class slides by its width.
	/// </summary>
	[Fact]
	public async Task AHorizontalPanel_SlidesByItsWidth() {
		var opening = await this.Measure("#toggle-sideways", "#sideways", "offsetWidth");

		Assert.Contains(opening, size => size > 0 && size < 300);
		await Assertions.Expect(this.page.Locator("#sideways")).ToHaveClassAsync(new Regex(@"^collapse collapse-horizontal\s+show$"));
	}

	/// <summary>
	/// A visitor whose system asks for less motion gets the panel at once: Bootstrap's own styles turn the
	/// transition off for them.
	/// </summary>
	[Fact]
	public async Task APanel_DoesNotSlideWithReducedMotion() {
		await this.context.DisposeAsync();
		await this.Open(ReducedMotion.Reduce);

		var opening = await this.Measure("#toggle", "#panel", "offsetHeight");

		Assert.DoesNotContain(opening, size => size > 0 && size < 200);
		Assert.Equal(200, opening.Last());
		await Assertions.Expect(this.page.Locator("#panel")).ToHaveClassAsync(new Regex(@"^collapse\s+show$"));
	}

	/// <summary>
	/// A visitor who changes their mind mid-slide gets what the last click asked for: the panel turns back from
	/// where it is and ends closed.
	/// </summary>
	[Fact]
	public async Task APanel_ClickedAgainMidSlide_TurnsBack() {
		await this.page.Locator("#toggle").ClickAsync();
		await this.page.WaitForFunctionAsync("() => document.querySelector('#panel').offsetHeight > 20");

		var sizes = await this.Measure("#toggle", "#panel", "offsetHeight");

		Assert.Equal(0, sizes.Last());
		Assert.DoesNotContain(200, sizes);
		Assert.True(sizes.Where(size => size > 0).Distinct().Count() > 3, "The panel snapped shut instead of sliding back.");
		await Assertions.Expect(this.page.Locator("#panel")).ToHaveClassAsync(new Regex(@"^collapse\s*$"));

		// The state behind the panel is closed too, so the next click opens it.
		await this.page.Locator("#toggle").ClickAsync();
		await Assertions.Expect(this.page.Locator("#panel")).ToHaveClassAsync(new Regex(@"\bshow\b"));
	}

	/// <summary>
	/// Opening an accordion item slides it open while the open one slides shut; one panel is left open and its
	/// button is the only one expanded.
	/// </summary>
	[Fact]
	public async Task AnAccordion_SlidesOneShutAsAnotherOpens() {
		var items = this.page.Locator("#accordion .accordion-item");
		var first = (await items.Nth(0).Locator(".accordion-collapse").GetAttributeAsync("id"))!;

		var closing = await this.Measure("#accordion .accordion-item:nth-child(2) button", $"[id='{first}']", "offsetHeight");

		Assert.Contains(closing, size => size > 0 && size < closing.First());
		Assert.Equal(0, closing.Last());
		await Assertions.Expect(this.page.Locator("#accordion .accordion-collapse.show")).ToHaveTextAsync("Free for 30 days.");
		await Assertions.Expect(this.page.Locator("#accordion [aria-expanded=true]")).ToHaveTextAsync("Returns");
	}

	private async Task Open(ReducedMotion reducedMotion) {
		this.context = await this.host.Browser.NewContextAsync(new BrowserNewContextOptions { ReducedMotion = reducedMotion });
		this.page = await this.context.NewPageAsync();
		this.page.Console += (_, message) => {
			if (message.Type == "error") {
				this.errors.Add(message.Text);
			}
		};

		await this.page.GotoAsync($"{this.host.Address}/collapse");
		await this.page.Locator("#ready").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
	}

	// Clicks inside the page and reads the panel's size on every frame of the next second.
	private async Task<Double[]> Measure(String button, String panel, String size) {
		return await this.page.EvaluateAsync<Double[]>(
			"""
			async ([button, panel, size]) => {
				let element = document.querySelector(panel);
				let sizes = [];
				let end = performance.now() + 1000;

				document.querySelector(button).click();

				while (performance.now() < end) {
					await new Promise(requestAnimationFrame);
					sizes.push(element[size]);
				}

				return sizes;
			}
			""",
			new[] { button, panel, size }
		);
	}
}
