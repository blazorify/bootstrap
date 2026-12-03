using System;
using System.Globalization;
using Blazorify.Bootstrap.Masking;

namespace Blazorify.Bootstrap.Tests.Masking;

/// <summary>
/// The masks as the server applies them: the first render, and reading what the browser sends.
/// </summary>
public class MaskTest {
	/// <summary>
	/// A text gives up the entry in it, and the entry is written back the one way the mask writes it.
	/// </summary>
	[Theory]
	[MemberData(nameof(MaskCases.Data), MemberType = typeof(MaskCases))]
	public void Mask_ReadsAndWrites(String mask, String text, String entry, String? written) {
		var sut = MaskCases.Create(mask);

		Assert.Equal(entry, sut.Read(text));

		if (written is not null) {
			Assert.Equal(written, sut.Write(entry));
		}
	}

	/// <summary>
	/// A written text reads back as the same entry. Where it did not, the server would overwrite what is being typed.
	/// </summary>
	[Theory]
	[MemberData(nameof(MaskCases.Data), MemberType = typeof(MaskCases))]
	public void Mask_ReadsWhatItWrote(String mask, String text, String entry, String? written) {
		var sut = MaskCases.Create(mask);

		Assert.Equal(entry, sut.Read(sut.Write(sut.Read(text))));
		Assert.True(written is null || sut.Write(sut.Read(written)) == written);
	}

	/// <summary>
	/// Every currency amount reads back as itself in every culture .NET knows, whatever its sign and separators.
	/// </summary>
	[Fact]
	public void NumberMask_AnyCulture_ReadsWhatItWrote() {
		foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures)) {
			var sut = NumberMask.ForMoney(culture, null, typeof(Decimal?));

			foreach (var entry in new[] { "1", "-12", "123", "1234", "1234567", "-98765432" }) {
				Assert.True(entry == sut.Read(sut.Write(entry)), $"{culture.Name}: {entry} was written {sut.Write(entry)} and read {sut.Read(sut.Write(entry))}");
			}
		}
	}

	/// <summary>
	/// A bound value shows at least the currency's decimals and every decimal it has: a value of 1234.567 once
	/// showed as 1234.57, a different amount from the one stored. A value that is no number shows nothing.
	/// </summary>
	[Theory]
	[InlineData(0.0, "0.00")]
	[InlineData(1234.5, "1234.50")]
	[InlineData(1234.567, "1234.567")]
	[InlineData(-0.001, "-0.001")]
	[InlineData(-0.0, "0.00")]
	[InlineData(Double.NaN, "")]
	[InlineData(Double.PositiveInfinity, "")]
	public void NumberMask_FromValue(Double value, String entry) {
		Assert.Equal(entry, NumberMask.ForMoney(CultureInfo.GetCultureInfo("en-US"), null, typeof(Double)).FromValue(value));
	}

	/// <summary>
	/// A value can show more decimals than its currency, such as 1234.5 switched to yen. Read against the text it
	/// was shown in, it keeps them, so typing elsewhere in it does not drop the .5.
	/// </summary>
	[Theory]
	[InlineData("ja-JP", "￥1,234.5", "￥1,234.5", "1234.5")]
	[InlineData("ja-JP", "￥11,234.5", "￥1,234.5", "11234.5")]
	[InlineData("en-US", "$1.2394", "$1.239", "1.239")]
	[InlineData("en-US", "$1.239", "$1.23", "1.23")]
	public void NumberMask_ReadAgainstThePrevious_KeepsItsDecimals(String culture, String text, String previous, String entry) {
		Assert.Equal(entry, NumberMask.ForMoney(CultureInfo.GetCultureInfo(culture), null, typeof(Decimal?)).Read(text, previous));
	}

	/// <summary>
	/// Leaving a yen field that shows 1234.5 keeps the .5 it shows.
	/// </summary>
	[Fact]
	public void NumberMask_Complete_KeepsDecimalsTheCurrencyLacks() {
		Assert.Equal("1234.5", NumberMask.ForMoney(CultureInfo.GetCultureInfo("ja-JP"), null, typeof(Decimal?)).Complete("1234.5"));
	}

	/// <summary>
	/// A whole number type has no decimals to type.
	/// </summary>
	[Fact]
	public void NumberMask_WholeNumber_HasNoDecimals() {
		Assert.Equal("1234", NumberMask.ForMoney(CultureInfo.GetCultureInfo("en-US"), null, typeof(Int32)).Read("1234.56"));
	}

	/// <summary>
	/// Everything known about a number: Moldova's 0691 23 456 is +37369123456 and valid; a number begun without a
	/// country has no E.164 to give; +1 416 is Canada, though Canada shares +1 with the United States.
	/// </summary>
	[Theory]
	[InlineData("MD", "0691 23 456", "MD", "+37369123456", "0691 23 456", "+373 691 23 456", true)]
	[InlineData("MD", "0691 2", "MD", "+3736912", "0691 2", "+373 691 2", false)]
	[InlineData(null, "+1 416-555-0123", "CA", "+14165550123", "(416) 555-0123", "+1 416-555-0123", true)]
	[InlineData(null, "+1 202-555-0123", "US", "+12025550123", "(202) 555-0123", "+1 202-555-0123", true)]
	[InlineData(null, "069123456", null, null, "069123456", "069123456", false)]
	public void PhoneMask_Describe(String? country, String text, String? found, String? e164, String national, String international, Boolean valid) {
		var number = new PhoneMask(country, PhoneFormat.National).Describe(text);

		Assert.Equal(text, number.Formatted);
		Assert.Equal(found, number.Country);
		Assert.Equal(e164, number.E164);
		Assert.Equal(national, number.National);
		Assert.Equal(international, number.International);
		Assert.Equal(valid, number.IsValid);
	}

	/// <summary>
	/// A bound E.164 value is shown the way the field writes numbers.
	/// </summary>
	[Theory]
	[InlineData("MD", "+37369123456", "69123456")]
	[InlineData("MD", "+40712345678", "+40712345678")]
	[InlineData(null, "+37369123456", "+37369123456")]
	[InlineData("MD", null, "")]
	public void PhoneMask_FromValue(String? country, String? value, String entry) {
		Assert.Equal(entry, new PhoneMask(country, PhoneFormat.National).FromValue(value));
	}

	/// <summary>
	/// The value bound is E.164 whenever the country is known, and what was typed when it is not.
	/// </summary>
	[Theory]
	[InlineData("MD", "69123456", "+37369123456")]
	[InlineData("MD", "+40712345678", "+40712345678")]
	[InlineData(null, "069123456", "069123456")]
	[InlineData("MD", "", null)]
	public void PhoneMask_TryGetValue(String? country, String entry, String? value) {
		Assert.True(new PhoneMask(country, PhoneFormat.National).TryGetValue<String>(entry, out var result));
		Assert.Equal(value, result);
	}
}
