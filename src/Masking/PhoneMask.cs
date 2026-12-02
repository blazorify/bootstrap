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

	public PhoneMask(String? country, PhoneFormat format) {
		this.territory = Phones.Find(country);
		this.international = format == PhoneFormat.International;
	}

	/// <inheritdoc />
	public Object Options {
		get {
			return new {
				kind = "phone",
				country = this.territory?.ID,
				this.international,
			};
		}
	}

	/// <inheritdoc />
	public String Read(String text) {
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
		var number = entry.Length == 0 ? null
			: entry[0] == '+' || this.territory is null ? entry
			: $"+{this.territory.Code}{entry}";

		return BindConverter.TryConvertTo(number, CultureInfo.InvariantCulture, out value);
	}

	/// <summary>
	/// Everything known about the number a text holds.
	/// </summary>
	public PhoneNumber Describe(String text) {
		var entry = this.Read(text);
		var found = entry.StartsWith('+') ? Phones.FindByCode(entry[1..])
			: this.territory is not null ? (this.territory, entry)
			: null;

		if (found is not { } number || number.Number.Length == 0) {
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
}
