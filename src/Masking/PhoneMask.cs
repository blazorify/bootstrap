using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap.Masking;

/// <summary>
/// A phone number written the way its country writes it. With a country, the entry is the national number and
/// the national prefix or <c>+</c> and calling code are the mask's. A number typed with <c>+</c> is the
/// visitor's own, and is written the way the country its calling code belongs to writes it.
/// </summary>
internal sealed class PhoneMask : IMask {
	private const Int32 MaxDigits = 17;

	private readonly Phones.Territory? territory;
	private readonly Boolean international;
	private readonly PatternMask? pattern;
	private readonly String[]? countries;

	/// <param name="country">The ISO 3166 code of the country, or <c>null</c> while it is unknown.</param>
	/// <param name="format">Whether a number of that country is written the national way or with its calling code.</param>
	/// <param name="pattern">A developer's own pattern to show instead of the country's format.</param>
	/// <param name="countries">The only countries a number typed with <c>+</c> may belong to, or <c>null</c> for any.</param>
	public PhoneMask(String? country, PhoneFormat format, String? pattern = null, String[]? countries = null) {
		this.territory = Phones.Find(country);
		this.international = format == PhoneFormat.International;
		this.pattern = String.IsNullOrEmpty(pattern) ? null : new PatternMask(pattern);
		this.countries = countries;
	}

	/// <inheritdoc />
	public Object Options {
		get {
			if (this.pattern is not null) {
				return this.pattern.Options;
			}

			return new {
				kind = "phone",
				country = this.territory?.ID,
				this.international,
				this.countries,
			};
		}
	}

	/// <inheritdoc />
	public String Read(String text) {
		if (this.pattern is not null) {
			return this.pattern.Read(text);
		}

		var digits = new String(text.Where(Char.IsAsciiDigit).Take(MaxDigits).ToArray());

		if (text.TrimStart().StartsWith('+')) {
			// Only the field's own "+373 " is the mask's; any other code was typed.
			return this.territory is not null && this.international && digits.StartsWith(this.territory.Code, StringComparison.Ordinal)
				? digits[this.territory.Code.Length..]
				: $"+{digits}";
		}

		var prefix = this.territory?.PrefixForParsing ?? this.territory?.Prefix;

		if (prefix is not null && Regex.Match(digits, $"^(?:{prefix})") is { Success: true, Length: > 0 } found) {
			return digits[found.Length..];
		}

		return digits;
	}

	/// <inheritdoc />
	public String Read(String text, String previous) {
		return this.Read(text);
	}

	/// <inheritdoc />
	public String Write(String entry) {
		if (this.pattern is not null) {
			return this.pattern.Write(entry);
		}

		return this.Render(entry).Text;
	}

	/// <summary>
	/// The text for an entry, and which of its characters the visitor entered.
	/// </summary>
	public (String Text, Boolean[] Entered) Render(String entry) {
		if (entry.Length == 0) {
			return (String.Empty, []);
		}

		if (entry[0] == '+') {
			var digits = entry[1..];

			if (Phones.FindByCode(digits) is not { } found || found.Number.Length == 0) {
				return (entry, entry.Select(_ => true).ToArray());
			}

			return Phones.Write(found.Territory, found.Number, true, true);
		}

		if (this.territory is null) {
			return (entry, entry.Select(_ => true).ToArray());
		}

		return Phones.Write(this.territory, entry, this.international, false);
	}

	/// <inheritdoc />
	public String Complete(String entry) {
		return entry;
	}

	/// <inheritdoc />
	public String FromValue(Object? value) {
		var text = value?.ToString() ?? String.Empty;

		if (this.pattern is not null) {
			var plain = this.Plain();

			return this.pattern.Read(plain.Write(plain.FromValue(value)));
		}

		if (this.territory is not null && text.StartsWith('+')) {
			var digits = new String(text.Where(Char.IsAsciiDigit).ToArray());

			if (Phones.FindByCode(digits) is { } found && found.Territory.Code == this.territory.Code) {
				return found.Number;
			}
		}

		return this.Read(text);
	}

	/// <inheritdoc />
	public Boolean TryGetValue<TValue>(String entry, out TValue? value) {
		if (this.pattern is not null) {
			return this.Plain().TryGetValue(this.Plain().Read(entry), out value);
		}

		// A number of a country the field does not take has no value.
		var number = entry.Length == 0 || this.IsForeign(entry) ? null
			: entry[0] == '+' || this.territory is null ? entry
			: $"+{this.territory.Code}{entry}";

		return BindConverter.TryConvertTo(number, CultureInfo.InvariantCulture, out value);
	}

	/// <summary>
	/// Everything known about the number a text holds.
	/// </summary>
	public PhoneNumber Describe(String text) {
		if (this.pattern is not null) {
			var plain = this.Plain().Describe(this.pattern.Read(text));

			return new PhoneNumber {
				Typed = plain.Typed,
				Formatted = text,
				National = plain.National,
				International = plain.International,
				E164 = plain.E164,
				Country = plain.Country,
				IsValid = plain.IsValid,
			};
		}

		var entry = this.Read(text);
		var found = entry.StartsWith('+') ? Phones.FindByCode(entry[1..])
			: this.territory is not null ? (this.territory, entry)
			: null;

		if (found is not { } number || number.Number.Length == 0 || this.IsForeign(entry)) {
			return new PhoneNumber {
				Typed = entry,
				Formatted = text,
				National = entry,
				International = entry,
			};
		}

		return new PhoneNumber {
			Typed = new String(text.Where(character => Char.IsAsciiDigit(character) || character == '+').ToArray()),
			Formatted = text,
			National = Phones.Write(number.Territory, number.Number, false, false).Text,
			International = Phones.Write(number.Territory, number.Number, true, false).Text,
			E164 = $"+{number.Territory.Code}{number.Number}",
			Country = number.Territory.ID,
			IsValid = Phones.IsValid(number.Territory, number.Number),
		};
	}

	/// <summary>
	/// Whether an entry typed with <c>+</c> has the calling code of a country the field does not take.
	/// </summary>
	private Boolean IsForeign(String entry) {
		return this.countries is not null
			&& entry.StartsWith('+')
			&& Phones.FindByCode(entry[1..]) is { } found
			&& this.countries.Contains(found.Territory.ID) == false;
	}

	/// <summary>
	/// This mask without the developer's pattern, which still reads and describes the number.
	/// </summary>
	private PhoneMask Plain() {
		return new PhoneMask(this.territory?.ID, this.international ? PhoneFormat.International : PhoneFormat.National, null, this.countries);
	}
}
