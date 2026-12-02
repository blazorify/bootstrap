using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Blazorify.Bootstrap.Masking;

namespace Blazorify.Bootstrap.Tests.Masking;

/// <summary>
/// What each mask reads from a text and writes back. The C# engine and the script both run every case.
/// </summary>
public static class MaskCases {
	private const String Phone = "(000) 000-0000";

	public static readonly (String Mask, String Text, String Entry, String Written)[] All = [
		(Phone, "", "", ""),
		(Phone, "555", "555", "(555"),
		(Phone, "5551234567", "5551234567", "(555) 123-4567"),
		(Phone, "555-123-4567", "5551234567", "(555) 123-4567"),
		(Phone, "(555) 123-4567", "5551234567", "(555) 123-4567"),
		(Phone, "55512345678", "5551234567", "(555) 123-4567"),
		(Phone, "abc", "", ""),
		("+1 (000) 000-0000", "+1 555 123 4567", "5551234567", "+1 (555) 123-4567"),
		("LLL-000", "abc123", "abc123", "abc-123"),
		("LLL-000", "a1b2c3", "abc3", "abc-3"),
		("LLL", "ășț", "ășț", "ășț"),
		("AAA-A", "a1b2", "a1b2", "a1b-2"),
		("0000 0000 0000 0000", "4111111111111111", "4111111111111111", "4111 1111 1111 1111"),
		(@"\A\0-00", "12", "12", "A0-12"),
		("0000-00", "١٢٣٤", "", ""),
		("money:en-US", "", "", ""),
		("money:en-US", "5", "5", "$5"),
		("money:en-US", "0.5", "0.5", "$0.5"),
		("money:en-US", "-5", "-5", "-$5"),
		("money:en-US", "abc", "", ""),
		("money:en-US", "-", "-", "-$"),
		("money:en-US", "1234.56", "1234.56", "$1,234.56"),
		("money:en-US", "12345.67", "12345.67", "$12,345.67"),
		("money:en-US", "1234567890.12", "1234567890.12", "$1,234,567,890.12"),
		("money:en-US", "$1,234.", "1234.", "$1,234."),
		("money:en-US", "1,234", "1234", "$1,234"),
		("money:en-US", "1234,56", "1234.56", "$1,234.56"),
		("money:en-US", "1.234,56", "1234.56", "$1,234.56"),
		("money:en-US", "1.234.567", "1234567", "$1,234,567"),
		("money:en-US", "1.239", "1.23", "$1.23"),
		("money:en-US", "$000", "000", "$000"),
		("money:de-DE", "1234,56", "1234.56", "1.234,56 €"),
		("money:de-DE", "1234.56", "1234.56", "1.234,56 €"),
		("money:de-DE", "1.234", "1234", "1.234 €"),
		("money:de-DE", "-1.234,5 €", "-1234.5", "-1.234,5 €"),
		("money:fr-FR", "1234.56", "1234.56", "1 234,56 €"),
		("money:ro-MD", "1234,56", "1234.56", "1.234,56 L"),
		("money:en-IN", "1234567.5", "1234567.5", "₹12,34,567.5"),
		("money:en-US:KWD", "1.2345", "1.234", null!),
		("money:de-DE:USD", "1234,56", "1234.56", "1.234,56 $"),
		("money:en-CA:USD", "1234.56", "1234.56", "USD 1,234.56"),
		("money:en-US:JPY", "1234.56", "1234", null!),
		("money:en-US:XTS", "5", "5", "XTS 5"),
		("money:", "5.5", "5.5", "5.5"),
	];

	public static IEnumerable<Object?[]> Data() {
		return All.Select(item => new Object?[] { item.Mask, item.Text, item.Entry, item.Written });
	}

	internal static IMask Create(String mask) {
		if (mask.StartsWith("money:", StringComparison.Ordinal) == false) {
			return new PatternMask(mask);
		}

		var parts = mask.Split(':');

		return NumberMask.ForMoney(CultureInfo.GetCultureInfo(parts[1]), parts.ElementAtOrDefault(2), typeof(Decimal?));
	}
}
