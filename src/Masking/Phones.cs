using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Blazorify.Bootstrap.Masking;

/// <summary>
/// Every country's phone formats, from Google's libphonenumber. <c>masking.js</c> writes numbers the same way.
/// </summary>
internal static class Phones {
	private static readonly Lazy<List<Territory>> territories = new(Load);

	/// <summary>
	/// The countries in the data, in its order.
	/// </summary>
	public static IReadOnlyList<Territory> All {
		get {
			return territories.Value;
		}
	}

	/// <summary>
	/// The country with an ISO 3166 code, such as <c>MD</c>.
	/// </summary>
	public static Territory? Find(String? id) {
		return String.IsNullOrWhiteSpace(id) ? null : territories.Value.FirstOrDefault(territory => String.Equals(territory.ID, id, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>
	/// The calling code the digits after a <c>+</c> begin with, and the country of the rest of them.
	/// </summary>
	/// <remarks>No calling code begins another, so the first one found is the only one.</remarks>
	public static (Territory Territory, String Number)? FindByCode(String digits) {
		for (var length = 1; length <= Math.Min(3, digits.Length); length++) {
			var code = digits[..length];
			var sharing = territories.Value.Where(territory => territory.Code == code).ToList();

			if (sharing.Count > 0) {
				var number = digits[length..];
				var territory = sharing.FirstOrDefault(territory => territory.Leading is not null && Regex.IsMatch(number, $"^(?:{territory.Leading})"))
					?? sharing.FirstOrDefault(territory => territory.Detect is not null && Regex.IsMatch(number, $"^(?:{territory.Detect})$"))
					?? sharing.FirstOrDefault(territory => territory.Main)
					?? sharing[0];

				return (territory, number);
			}
		}

		return null;
	}

	/// <summary>
	/// Whether a national number is complete and of a kind its country uses.
	/// </summary>
	public static Boolean IsValid(Territory territory, String number) {
		return territory.Pattern is not null && Regex.IsMatch(number, $"^(?:{territory.Pattern})$");
	}

	/// <summary>
	/// A national number as it is written, complete or still being typed, and which characters of it are the
	/// number's own digits rather than the format's.
	/// </summary>
	public static (String Text, Boolean[] Entered) Write(Territory territory, String number, Boolean international, Boolean codeEntered) {
		var text = new StringBuilder();
		var entered = new List<Boolean>();

		if (international) {
			text.Append('+').Append(territory.Code).Append(' ');
			entered.Add(codeEntered);
			entered.AddRange(territory.Code.Select(_ => codeEntered));
			entered.Add(false);
		}

		var formats = (territory.Formats ?? territories.Value.FirstOrDefault(other => other.Code == territory.Code && other.Main)?.Formats ?? [])
			.Where(format => international == false || format.Intl != "NA")
			.Where(format => format.Leading is null || Regex.IsMatch(number, $"^(?:{format.Leading})"))
			.ToList();

		var chosen = formats.FirstOrDefault(format => Regex.IsMatch(number, $"^(?:{format.Pattern})$"));
		var slots = chosen is null ? null : Regex.Match(number, $"^(?:{chosen.Pattern})$");

		// A number still being typed takes the first format long enough to hold it, filled as far as it goes.
		if (chosen is null) {
			foreach (var format in formats) {
				var template = Regex.Match("999999999999999", $"^(?:{Regex.Replace(format.Pattern, @"\[[^\]]*\]", @"\d")})");

				if (template.Success && template.Length >= number.Length) {
					chosen = format;
					slots = template;
					break;
				}
			}
		}

		if (chosen is null || slots is null || number.Length == 0) {
			text.Append(number);
			entered.AddRange(number.Select(_ => true));

			return (text.ToString(), entered.ToArray());
		}

		var pattern = international ? chosen.Intl ?? chosen.Text : chosen.Text;

		if (international == false && chosen.Rule is not null) {
			pattern = pattern.Replace("$1", chosen.Rule.Replace("$FG", "$1"));
		}

		var used = 0;
		var last = text.Length;

		for (var index = 0; index < pattern.Length && used < number.Length; index++) {
			if (pattern[index] == '$' && index + 1 < pattern.Length && Char.IsAsciiDigit(pattern[index + 1])) {
				var group = slots.Groups[pattern[index + 1] - '0'];
				var take = Math.Min(group.Length, number.Length - used);

				text.Append(number, used, take);
				entered.AddRange(Enumerable.Repeat(true, take));
				used += take;
				last = text.Length;
				index++;
			} else {
				text.Append(pattern[index]);
				entered.Add(false);
			}
		}

		// The format's characters after the last digit typed wait for the next one.
		return (text.ToString(0, last), entered.Take(last).ToArray());
	}

	private static List<Territory> Load() {
		var json = typeof(Phones).Assembly.GetResourceAsText("Blazorify.Bootstrap.Resources.Phone.phone-metadata.json");

		using (var document = JsonDocument.Parse(json)) {
			return document.RootElement.GetProperty("territories").EnumerateArray().Select(territory => new Territory(
				territory.GetProperty("id").GetString()!,
				territory.GetProperty("code").GetString()!,
				territory.TryGetProperty("main", out var main) && main.GetBoolean(),
				Read(territory, "prefix"),
				Read(territory, "prefixForParsing"),
				Read(territory, "leading"),
				Read(territory, "pattern"),
				Read(territory, "detect"),
				territory.TryGetProperty("formats", out var formats)
					? formats.EnumerateArray().Select(format => new Format(Read(format, "pattern")!, Read(format, "leading"), Read(format, "format")!, Read(format, "intl"), Read(format, "rule"))).ToArray()
					: null
			)).ToList();
		}
	}

	private static String? Read(JsonElement element, String name) {
		return element.TryGetProperty(name, out var value) ? value.GetString() : null;
	}

	/// <summary>
	/// A country's numbers: its calling code, the national prefix dialled before a number at home, and its formats.
	/// </summary>
	internal sealed record Territory(String ID, String Code, Boolean Main, String? Prefix, String? PrefixForParsing, String? Leading, String? Pattern, String? Detect, Format[]? Formats);

	/// <summary>
	/// One way of grouping a country's numbers, for the numbers that begin with <see cref="Leading"/>.
	/// </summary>
	internal sealed record Format(String Pattern, String? Leading, String Text, String? Intl, String? Rule);
}
