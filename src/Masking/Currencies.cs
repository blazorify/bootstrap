using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Blazorify.Bootstrap.Masking;

/// <summary>
/// The sign and decimals of each currency, taken from the cultures that use it.
/// </summary>
internal static class Currencies {
	private static readonly Lazy<Dictionary<String, Currency>> known = new(() => {
		return CultureInfo.GetCultures(CultureTypes.SpecificCultures)
			.Where(culture => culture.Name.Length > 0)
			.Select(culture => new { Code = new RegionInfo(culture.Name).ISOCurrencySymbol, Format = culture.NumberFormat })
			.GroupBy(use => use.Code, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(
				uses => uses.Key,
				uses => uses
					.GroupBy(use => new Currency(use.Format.CurrencySymbol, use.Format.CurrencyDecimalDigits))
					.OrderByDescending(same => same.Count())
					.ThenBy(same => same.Key.Symbol, StringComparer.Ordinal)
					.First()
					.Key,
				StringComparer.OrdinalIgnoreCase
			);
	});

	/// <summary>
	/// The sign to show for a currency in a culture.
	/// </summary>
	public static Currency Find(CultureInfo culture, String? code) {
		// The invariant culture belongs to no country, so it has only a placeholder sign.
		var own = culture.Name.Length == 0
			? new Currency(String.Empty, 2)
			: new Currency(culture.NumberFormat.CurrencySymbol, culture.NumberFormat.CurrencyDecimalDigits);

		if (String.IsNullOrWhiteSpace(code)) {
			return own;
		}

		if (culture.Name.Length > 0 && new RegionInfo(culture.Name).ISOCurrencySymbol.Equals(code, StringComparison.OrdinalIgnoreCase)) {
			return own;
		}

		if (known.Value.TryGetValue(code, out var currency) == false) {
			return new Currency(code.ToUpperInvariant(), 2);
		}

		// Two currencies can share a sign, and a Canadian reads a bare $ as Canadian dollars.
		return currency.Symbol == own.Symbol ? currency with { Symbol = code.ToUpperInvariant() } : currency;
	}

	internal sealed record Currency(String Symbol, Int32 Decimals);
}
