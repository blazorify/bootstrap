using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap.Masking;

/// <summary>
/// A grouped number with a currency sign, as a culture writes it. An entry is the number in invariant form.
/// </summary>
internal sealed class NumberMask : IMask {
	private readonly String prefix;
	private readonly String suffix;
	private readonly Char group;
	private readonly Char point;
	private readonly Int32[] groupSizes;
	private readonly Int32 decimals;
	private readonly Boolean zeroWhenEmpty;

	public NumberMask(String prefix, String suffix, Char group, Char point, Int32[] groupSizes, Int32 decimals, Boolean zeroWhenEmpty) {
		this.prefix = prefix;
		this.suffix = suffix;
		this.group = group;
		this.point = point;
		this.groupSizes = groupSizes;
		this.decimals = decimals;
		this.zeroWhenEmpty = zeroWhenEmpty;
	}

	/// <inheritdoc />
	public Object Options {
		get {
			return new {
				kind = "number",
				this.prefix,
				this.suffix,
				group = this.group.ToString(),
				point = this.point.ToString(),
				this.groupSizes,
				this.decimals,
			};
		}
	}

	/// <summary>
	/// The mask for an amount of a currency, written the way a culture writes money.
	/// </summary>
	/// <param name="culture">The culture whose separators and sign position are used.</param>
	/// <param name="currency">The ISO 4217 code, or <c>null</c> for the culture's own currency.</param>
	/// <param name="type">The bound type: a whole number has no decimals, a nullable one may be empty.</param>
	public static NumberMask ForMoney(CultureInfo culture, String? currency, Type type) {
		ArgumentNullException.ThrowIfNull(culture);
		ArgumentNullException.ThrowIfNull(type);

		var format = culture.NumberFormat;
		var sign = Currencies.Find(culture, currency);
		var pattern = format.CurrencyPositivePattern;
		var gap = pattern is 2 or 3 ? " " : String.Empty;

		if (gap.Length == 0 && sign.Symbol.Length > 0 && Char.IsLetter(pattern == 0 ? sign.Symbol[^1] : sign.Symbol[0])) {
			gap = " ";
		}

		if (sign.Symbol.Length == 0) {
			gap = String.Empty;
		}

		var underlying = Nullable.GetUnderlyingType(type) ?? type;
		var whole = underlying.IsPrimitive && underlying != typeof(Double) && underlying != typeof(Single);

		return new NumberMask(
			pattern is 0 or 2 ? sign.Symbol + gap : String.Empty,
			pattern is 1 or 3 ? gap + sign.Symbol : String.Empty,
			format.CurrencyGroupSeparator.FirstOrDefault(','),
			format.CurrencyDecimalSeparator.FirstOrDefault('.'),
			format.CurrencyGroupSizes,
			whole ? 0 : sign.Decimals,
			type.IsValueType && Nullable.GetUnderlyingType(type) is null
		);
	}

	/// <inheritdoc />
	public String Read(String text) {
		return this.Read(text, this.decimals);
	}

	/// <inheritdoc />
	/// <remarks>A value of 1234.5 shown in yen keeps its .5 while the visitor edits the whole part.</remarks>
	public String Read(String text, String previous) {
		var held = this.Read(previous, Int32.MaxValue);
		var dot = held.IndexOf('.');

		return this.Read(text, Math.Max(this.decimals, dot < 0 ? 0 : held.Length - dot - 1));
	}

	private String Read(String text, Int32 decimals) {
		var body = text;

		foreach (var sign in new[] { this.prefix.Trim(), this.suffix.Trim() }) {
			var start = sign.Length == 0 ? -1 : body.IndexOf(sign, StringComparison.Ordinal);

			if (start >= 0) {
				body = body.Remove(start, sign.Length);
			}
		}

		var first = body.IndexOfAny(['0', '1', '2', '3', '4', '5', '6', '7', '8', '9']);
		var minus = body.IndexOfAny(['-', '−']);
		var entry = new StringBuilder(minus >= 0 && (first < 0 || minus < first) ? "-" : String.Empty);

		var point = this.FindPoint(body);

		for (var index = 0; index < body.Length; index++) {
			if (index == point && decimals == 0) {
				break;
			}

			if (index == point) {
				entry.Append('.');
			} else if (Char.IsAsciiDigit(body[index])) {
				entry.Append(body[index]);
			}
		}

		var result = entry.ToString();
		var dot = result.IndexOf('.');

		return dot >= 0 && result.Length - dot - 1 > decimals ? result[..(dot + 1 + decimals)] : result;
	}

	/// <inheritdoc />
	public String Write(String entry) {
		if (entry.Length == 0) {
			return String.Empty;
		}

		var negative = entry[0] == '-';
		var parts = (negative ? entry[1..] : entry).Split('.');
		var whole = new StringBuilder();
		var size = 0;
		var run = 0;

		for (var index = parts[0].Length - 1; index >= 0; index--) {
			var limit = this.groupSizes.Length == 0 ? 0 : this.groupSizes[Math.Min(size, this.groupSizes.Length - 1)];

			if (limit > 0 && run == limit) {
				whole.Insert(0, this.group);
				size++;
				run = 0;
			}

			whole.Insert(0, parts[0][index]);
			run++;
		}

		var fraction = parts.Length > 1 ? this.point + parts[1] : String.Empty;

		return $"{(negative ? "-" : String.Empty)}{this.prefix}{whole}{fraction}{this.suffix}";
	}

	/// <inheritdoc />
	public String Complete(String entry) {
		var negative = entry.StartsWith('-');
		var parts = entry.TrimStart('-').Split('.');
		var fraction = parts.Length > 1 ? parts[1] : String.Empty;

		if (parts[0].Length == 0 && fraction.Length == 0 && this.zeroWhenEmpty == false) {
			return String.Empty;
		}

		var whole = parts[0].TrimStart('0');
		var result = whole.Length == 0 ? "0" : whole;

		if (this.decimals > 0 || fraction.Length > 0) {
			result = $"{result}.{fraction.PadRight(this.decimals, '0')}";
		}

		return negative && result.AsSpan().ContainsAnyInRange('1', '9') ? $"-{result}" : result;
	}

	/// <inheritdoc />
	public String FromValue(Object? value) {
		var number = value is String text && Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : value;

		if (number is not IFormattable formattable) {
			return String.Empty;
		}

		// Every decimal the value has is shown: rounding to the currency would show an amount that is not stored.
		var result = formattable.ToString("0.############################", CultureInfo.InvariantCulture);

		// Not a number, and the infinities, have no digits to show.
		if (result.AsSpan().ContainsAnyInRange('0', '9') == false) {
			return String.Empty;
		}

		if (result.AsSpan().ContainsAnyInRange('1', '9') == false) {
			result = result.TrimStart('-');
		}

		var dot = result.IndexOf('.');
		var places = dot < 0 ? 0 : result.Length - dot - 1;

		if (places < this.decimals) {
			result = (dot < 0 ? result + "." : result) + new String('0', this.decimals - places);
		}

		return result;
	}

	/// <inheritdoc />
	public Boolean TryGetValue<TValue>(String entry, out TValue? value) {
		// A lone sign or point is a number the visitor has only begun.
		if (entry.AsSpan().ContainsAnyInRange('0', '9') == false) {
			return BindConverter.TryConvertTo(String.Empty, CultureInfo.InvariantCulture, out value) || typeof(TValue).IsValueType;
		}

		return BindConverter.TryConvertTo(entry.TrimEnd('.'), CultureInfo.InvariantCulture, out value);
	}

	/// <summary>
	/// Where the decimals start. A pasted number may use another culture's separators, and reading its point
	/// as a group would store a hundred times the amount.
	/// </summary>
	private Int32 FindPoint(String body) {
		var separators = Enumerable.Range(0, body.Length).Where(index => body[index] == '.' || body[index] == ',' || body[index] == this.point).ToList();

		if (separators.Count == 0) {
			return -1;
		}

		var last = separators[^1];
		var count = separators.Count(index => body[index] == body[last]);

		if (count > 1) {
			return -1;
		}

		if (separators.Count > 1 || body[last] == this.point) {
			return last;
		}

		var following = body[last..].Count(Char.IsAsciiDigit);

		return following == this.groupSizes.FirstOrDefault(3) ? -1 : last;
	}
}
