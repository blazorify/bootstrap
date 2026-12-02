using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap.Masking;

/// <summary>
/// A mask spelled out character by character, such as <c>(000) 000-0000</c>.
/// </summary>
internal sealed class PatternMask : IMask {
	private readonly List<Slot> slots = [];

	public PatternMask(String pattern) {
		ArgumentNullException.ThrowIfNull(pattern);

		for (var index = 0; index < pattern.Length; index++) {
			switch (pattern[index]) {
				case '0' or '9' or '#':
					this.slots.Add(new Slot("digit", null));
					break;

				case 'L' or '?':
					this.slots.Add(new Slot("letter", null));
					break;

				case 'A' or 'a':
					this.slots.Add(new Slot("any", null));
					break;

				case '\\' when index + 1 < pattern.Length:
					index++;
					this.slots.Add(new Slot(null, pattern[index].ToString()));
					break;

				default:
					this.slots.Add(new Slot(null, pattern[index].ToString()));
					break;
			}
		}
	}

	/// <inheritdoc />
	public Object Options {
		get {
			return new {
				kind = "pattern",
				slots = this.slots.Select(slot => new { accepts = slot.Accepts, literal = slot.Literal }),
			};
		}
	}

	/// <inheritdoc />
	public String Read(String text, String previous) {
		return this.Read(text);
	}

	/// <inheritdoc />
	public String Read(String text) {
		var entry = new StringBuilder();
		var position = 0;

		foreach (var character in text) {
			var next = position;

			while (next < this.slots.Count && this.slots[next].Literal is not null && this.slots[next].Literal != character.ToString()) {
				next++;
			}

			if (next >= this.slots.Count) {
				continue;
			}

			if (this.slots[next].Literal is not null) {
				position = next + 1;
			} else if (Fits(character, this.slots[next])) {
				entry.Append(character);
				position = next + 1;
			}
		}

		return entry.ToString();
	}

	/// <inheritdoc />
	public String Write(String entry) {
		var text = new StringBuilder();
		var index = 0;

		foreach (var slot in this.slots) {
			if (index >= entry.Length) {
				break;
			}

			if (slot.Literal is not null) {
				text.Append(slot.Literal);
			} else {
				text.Append(entry[index]);
				index++;
			}
		}

		return text.ToString();
	}

	/// <inheritdoc />
	public String Complete(String entry) {
		return entry;
	}

	/// <inheritdoc />
	public String FromValue(Object? value) {
		var entry = new StringBuilder();
		var open = this.slots.Where(slot => slot.Literal is null).ToList();

		foreach (var character in Convert.ToString(value, CultureInfo.InvariantCulture) ?? String.Empty) {
			if (entry.Length < open.Count && Fits(character, open[entry.Length])) {
				entry.Append(character);
			}
		}

		return entry.ToString();
	}

	/// <inheritdoc />
	public Boolean TryGetValue<TValue>(String entry, out TValue? value) {
		if (entry.Length == 0 && typeof(TValue) != typeof(String)) {
			value = default(TValue);
			return true;
		}

		return BindConverter.TryConvertTo(entry, CultureInfo.InvariantCulture, out value);
	}

	private static Boolean Fits(Char character, Slot slot) {
		return slot.Accepts switch {
			"digit" => Char.IsAsciiDigit(character),
			"letter" => Char.IsLetter(character),
			_ => Char.IsLetter(character) || Char.IsAsciiDigit(character),
		};
	}

	private sealed record Slot(String? Accepts, String? Literal);
}
