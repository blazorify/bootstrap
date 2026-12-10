using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Tests.Masking;
using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// The masked inputs under a real keyboard, on a server that answers every key.
/// </summary>
public sealed class MaskingTest : IClassFixture<BrowserHost>, IAsyncLifetime {
	private readonly BrowserHost host;
	private readonly List<String> errors = [];
	private IBrowserContext context = null!;
	private IPage page = null!;

	public MaskingTest(BrowserHost host) {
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

		await this.page.GotoAsync($"{this.host.Address}/masking");
		await this.page.Locator("#ready").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
	}

	public async Task DisposeAsync() {
		await this.context.DisposeAsync();

		Assert.Empty(this.errors);
	}

	/// <summary>
	/// Every key lands where the visitor meant it, and the server never overwrites what they are typing.
	/// <c>|</c> marks the caret; a word in braces is a key, anything else is typed.
	/// </summary>
	[Theory]
	[InlineData("us", "5", "$5|", "5")]
	[InlineData("us", "1234.56", "$1,234.56|", "1234.56")]
	[InlineData("us", "12345.67", "$12,345.67|", "12345.67")]
	[InlineData("us", "0.5", "$0.5|", "0.5")]
	[InlineData("us", ".5", "$0.5|", "0.5")]
	[InlineData("us", "05", "$5|", "5")]
	[InlineData("us", "-5", "-$5|", "-5")]
	[InlineData("us", "abc", "|", "null")]
	[InlineData("us", "1.239", "$1.23|", "1.23")]
	[InlineData("us", "1.2.3", "$1.23|", "1.23")]
	[InlineData("us", "1234{Backspace}", "$123|", "123")]
	[InlineData("us", "5{Backspace}", "|", "null")]
	[InlineData("us", "1234{ArrowLeft}{ArrowLeft}{ArrowLeft}{Backspace}", "$|234", "234")]
	[InlineData("us", "1234{ArrowLeft}{ArrowLeft}{ArrowLeft}9", "$19|,234", "19234")]
	[InlineData("us", "1234{Home}9", "$9|1,234", "91234")]
	[InlineData("us", "1234{Home}{Delete}", "$|234", "234")]
	[InlineData("us", "1000{Home}{ArrowRight}{Delete}", "$|000", "0")]
	[InlineData("us", "1000{Home}{ArrowRight}{Delete}2", "$2|,000", "2000")]
	[InlineData("us", "1.50{ArrowLeft}{ArrowLeft}{Backspace}", "$1|.50", "1.5")]
	[InlineData("us", "1.50{ArrowLeft}{ArrowLeft}{ArrowLeft}{Delete}", "$1.|50", "1.5")]
	[InlineData("us", "1.50{ArrowLeft}{ArrowLeft}{ArrowLeft}.", "$1.|50", "1.5")]
	[InlineData("us", "12345{Control+a}7", "$7|", "7")]
	[InlineData("us", "12345{Control+a}{Backspace}", "|", "null")]
	[InlineData("de", "1234,56", "1.234,56| €", "1234.56")]
	[InlineData("de", "5{End}{Backspace}", "|", "null")]
	[InlineData("de", "12{End}3", "123| €", "123")]
	[InlineData("zero", "12", "$12|", "12")]
	[InlineData("phone", "5551234567", "(555) 123-4567|", "+15551234567")]
	[InlineData("phone", "(555) 123-4567", "(555) 123-4567|", "+15551234567")]
	[InlineData("phone", "55512345678", "(555) 123-4567|", "+15551234567")]
	[InlineData("phone", "5551{Backspace}", "(555|", "+1555")]
	[InlineData("phone", "5551234567{Home}{ArrowRight}{ArrowRight}{Delete}", "(5|51) 234-567", "+1551234567")]
	[InlineData("phone", "555123{Home}{ArrowRight}{ArrowRight}{ArrowRight}9", "(559|) 512-3", "+15595123")]
	[InlineData("phone", "5551234567{Home}{ArrowRight}9", "(|555) 123-4567", "+15551234567")]
	[InlineData("code", "abc123", "abc-123|", "abc123")]
	[InlineData("code", "1a2b3c4", "abc-4|", "abc4")]
	public async Task Typing_KeepsTheCaret(String id, String keys, String shown, String value) {
		await this.Press(id, keys);

		Assert.Equal(shown, await this.Shown(id));
		await Assertions.Expect(this.page.Locator($"#{id}-value")).ToHaveTextAsync(value);

		// Anything the server still had to say would have arrived by now.
		await this.page.WaitForTimeoutAsync(300);
		Assert.Equal(shown, await this.Shown(id));
	}

	/// <summary>
	/// A pasted number keeps its size whichever culture wrote it, and a pasted phone keeps every digit.
	/// </summary>
	[Theory]
	[InlineData("us", "1,234.56", "$1,234.56|", "1234.56")]
	[InlineData("us", "1.234,56", "$1,234.56|", "1234.56")]
	[InlineData("us", "$ 1,234", "$1,234|", "1234")]
	[InlineData("de", "1234.56", "1.234,56| €", "1234.56")]
	[InlineData("de", "1.234", "1.234| €", "1234")]
	[InlineData("phone", "555-123-4567", "(555) 123-4567|", "+15551234567")]
	[InlineData("code", "abc-123", "abc-123|", "abc123")]
	[InlineData("intl", "+1 555 123 4567", "+1 (555) 123-4567|", "5551234567")]
	public async Task Pasting_KeepsTheEntry(String id, String text, String shown, String value) {
		await this.page.Locator($"#{id}").ClickAsync();
		await this.page.Keyboard.InsertTextAsync(text);

		Assert.Equal(shown, await this.Shown(id));
		await Assertions.Expect(this.page.Locator($"#{id}-value")).ToHaveTextAsync(value);
	}

	/// <summary>
	/// A Moldovan number typed the way Moldovans dial it is written with Google's grouping and bound in E.164.
	/// </summary>
	[Fact]
	public async Task Typing_ANationalNumber_FormatsItTheCountrysWay() {
		await this.Press("md", "069123456");

		Assert.Equal("0691 23 456|", await this.Shown("md"));
		await Assertions.Expect(this.page.Locator("#md-value")).ToHaveTextAsync("+37369123456");
	}

	/// <summary>
	/// Another country's number written over a whole Moldovan one in a field showing "+373 " is that country's.
	/// Its "+" matched the field's own and was dropped, so +1 416 555 0123 became "+373 14165550123".
	/// </summary>
	[Fact]
	public async Task Replacing_ANumberWithAnotherCountrys_TakesItsCode() {
		await this.Press("md-international", "69123456");
		await Assertions.Expect(this.page.Locator("#md-international-value")).ToHaveTextAsync("+37369123456");

		await this.page.Locator("#md-international").FillAsync("+14165550123");

		Assert.Equal("+1 416-555-0123|", await this.Shown("md-international"));
		await Assertions.Expect(this.page.Locator("#md-international-value")).ToHaveTextAsync("+14165550123");
	}

	/// <summary>
	/// A number typed as fast as a paste-like keyboard sends it comes out whole. Typed without a pause between
	/// keys, the field went empty and bound +373609123456.
	/// </summary>
	[Theory]
	[InlineData("md", "069123456", "0691 23 456", "+37369123456")]
	[InlineData("us", "5551234567", "$5,551,234,567.00", "5551234567")]
	public async Task TypingWithoutPause_KeepsEveryKey(String id, String keys, String shown, String value) {
		await this.page.Locator($"#{id}").ClickAsync();
		await this.page.Keyboard.TypeAsync(keys);
		await this.page.Keyboard.PressAsync("Tab");

		await Assertions.Expect(this.page.Locator($"#{id}")).ToHaveValueAsync(shown);
		await Assertions.Expect(this.page.Locator($"#{id}-value")).ToHaveTextAsync(value);
	}

	/// <summary>
	/// A visitor whose country is unknown types +373, and the picker follows to Moldova.
	/// </summary>
	[Fact]
	public async Task Typing_ACallingCode_PicksTheCountry() {
		await this.Press("anywhere", "+37369123456");

		Assert.Equal("+373 691 23 456|", await this.Shown("anywhere"));
		await Assertions.Expect(this.page.Locator("#anywhere-value")).ToHaveTextAsync("+37369123456");
		await Assertions.Expect(this.page.Locator("#anywhere-country")).ToHaveTextAsync("MD");
		await Assertions.Expect(this.page.Locator(".input-group:has(#anywhere) .dropdown-toggle")).ToContainTextAsync("+373");
	}

	/// <summary>
	/// A field that serves Moldova, Romania and Ukraine does not turn Canadian when a +1 number is typed, and shows
	/// the number invalid.
	/// </summary>
	[Fact]
	public async Task Typing_AForeignCallingCode_IsRefused() {
		await this.Press("limited", "+14165550123");

		await Assertions.Expect(this.page.Locator("#limited-value")).ToHaveTextAsync("null");
		await Assertions.Expect(this.page.Locator("#limited-country")).ToHaveTextAsync("null");
		await Assertions.Expect(this.page.Locator(".input-group:has(#limited) .dropdown-toggle")).Not.ToContainTextAsync("+1");
		await Assertions.Expect(this.page.Locator("#limited")).ToHaveClassAsync(new Regex(@"(^|\s)is-invalid(\s|$)"));
	}

	/// <summary>
	/// Picking Romania from the list makes the number typed after it Romanian.
	/// </summary>
	[Fact]
	public async Task PickingACountry_FormatsTheNumberThatWay() {
		await this.page.Locator(".input-group:has(#anywhere) .dropdown-toggle").ClickAsync();
		await this.page.Locator(".input-group:has(#anywhere) .dropdown-item", new PageLocatorOptions { HasText = "+40" }).First.ClickAsync();
		await Assertions.Expect(this.page.Locator("#anywhere-country")).ToHaveTextAsync("RO");

		await this.Press("anywhere", "0712345678");

		Assert.Equal("0712 345 678|", await this.Shown("anywhere"));
		await Assertions.Expect(this.page.Locator("#anywhere-value")).ToHaveTextAsync("+40712345678");
	}

	/// <summary>
	/// The server is a second behind a fast typist, and must not bring back what it last knew.
	/// </summary>
	[Fact]
	public async Task Typing_OnASlowConnection_LosesNothing() {
		await this.page.EvaluateAsync(
			"""
			() => {
				const send = WebSocket.prototype.send;
				WebSocket.prototype.send = function (data) { setTimeout(() => send.call(this, data), 400); };
			}
			"""
		);

		await this.page.Locator("#us").PressSequentiallyAsync("1234567.89", new LocatorPressSequentiallyOptions { Delay = 60 });

		Assert.Equal("$1,234,567.89|", await this.Shown("us"));
		await Assertions.Expect(this.page.Locator("#us-value")).ToHaveTextAsync("1234567.89");
		Assert.Equal("$1,234,567.89|", await this.Shown("us"));
	}

	/// <summary>
	/// Leaving the field completes the decimals and raises one change, though the script wrote the value itself.
	/// </summary>
	[Theory]
	[InlineData("1234.5", "$1,234.50")]
	[InlineData("1234", "$1,234.00")]
	[InlineData("5", "$5.00")]
	public async Task Leaving_CompletesTheNumber_AndReportsOnce(String keys, String shown) {
		await this.Press("us", $"{keys}{{Tab}}");

		await Assertions.Expect(this.page.Locator("#us")).ToHaveValueAsync(shown);
		await Assertions.Expect(this.page.Locator("#changes")).ToHaveTextAsync("1");

		await this.Press("us", "{Tab}");
		await this.page.WaitForTimeoutAsync(300);
		await Assertions.Expect(this.page.Locator("#changes")).ToHaveTextAsync("1");
	}

	/// <summary>
	/// A field given another culture types in the new one.
	/// </summary>
	[Fact]
	public async Task ChangingTheCulture_TypesInTheNewOne() {
		await Assertions.Expect(this.page.Locator("#swap")).ToHaveValueAsync("$1,234.50");
		await this.page.Locator("#swap-culture").ClickAsync();
		await Assertions.Expect(this.page.Locator("#swap")).ToHaveValueAsync("1.234,50 €");

		await this.page.Locator("#swap").SelectTextAsync();
		await this.page.Keyboard.TypeAsync("9876,5");

		Assert.Equal("9.876,5| €", await this.Shown("swap"));
	}

	/// <summary>
	/// 1234.5 shown in yen keeps its .5 while the visitor types elsewhere, and takes no new decimal past it.
	/// </summary>
	[Fact]
	public async Task Typing_IntoMoreDecimalsThanTheCurrency_KeepsThem() {
		await Assertions.Expect(this.page.Locator("#yen")).ToHaveValueAsync("￥1,234.5");

		await this.page.Locator("#yen").FocusAsync();
		await this.page.Keyboard.PressAsync("End");
		await this.page.Keyboard.TypeAsync("6");
		Assert.Equal("￥1,234.5|", await this.Shown("yen"));

		await this.page.Keyboard.PressAsync("Home");
		await this.page.Keyboard.TypeAsync("1");
		Assert.Equal("￥1|1,234.5", await this.Shown("yen"));
		await Assertions.Expect(this.page.Locator("#yen-value")).ToHaveTextAsync("11234.5");
	}

	/// <summary>
	/// The script reads and writes exactly as the server does, case by case.
	/// </summary>
	[Fact]
	public async Task Script_AgreesWithTheServer() {
		foreach (var (mask, text, entry, _) in MaskCases.All) {
			var server = MaskCases.Create(mask);
			var result = await this.page.EvaluateAsync<String[]>(
				"""
				async ([options, text]) => {
					const { createMask } = await import('/_blazorify/bootstrap/masking.js');
					const mask = await createMask(JSON.parse(options));
					const entry = mask.read(text);
					return [entry, mask.write(entry)];
				}
				""",
				new[] { JsonSerializer.Serialize(server.Options), text }
			);

			Assert.Equal([mask, entry, server.Write(entry)], [mask, .. result]);
		}
	}

	private async Task Press(String id, String keys) {
		await this.page.Locator($"#{id}").ClickAsync();

		foreach (var part in keys.Split('{', '}')) {
			var isKey = part.Length > 1 && keys.Contains($"{{{part}}}", StringComparison.Ordinal);

			if (isKey) {
				await this.page.Keyboard.PressAsync(part);
			} else {
				await this.page.Keyboard.TypeAsync(part, new KeyboardTypeOptions { Delay = 30 });
			}
		}
	}

	private Task<String> Shown(String id) {
		return this.page.EvaluateAsync<String>(
			"id => { const e = document.getElementById(id); return e.value.slice(0, e.selectionStart) + '|' + e.value.slice(e.selectionEnd); }",
			id
		);
	}
}
