using System;

namespace Blazorify.Bootstrap.Masking;

/// <summary>
/// Translates between what an input shows and what the visitor entered into it.
/// </summary>
/// <remarks>
/// The entry is the text with everything the mask supplies taken out. <c>masking.js</c> holds the same rules
/// for the browser; where the two disagree, the server overwrites what the visitor is typing.
/// </remarks>
internal interface IMask {
	/// <summary>
	/// What the script needs to apply this mask.
	/// </summary>
	Object Options { get; }

	/// <summary>
	/// The entry held by a displayed or pasted text.
	/// </summary>
	String Read(String text);

	/// <summary>
	/// The entry held by a text the visitor edited from <paramref name="previous"/>: what was already there is
	/// kept even where the mask would not let it be typed.
	/// </summary>
	String Read(String text, String previous);

	/// <summary>
	/// The text to display for an entry.
	/// </summary>
	String Write(String entry);

	/// <summary>
	/// The entry to show once the visitor leaves the input.
	/// </summary>
	String Complete(String entry);

	/// <summary>
	/// The entry that stands for a bound value.
	/// </summary>
	String FromValue(Object? value);

	/// <summary>
	/// The bound value an entry stands for, or <c>false</c> when the type cannot hold it.
	/// </summary>
	Boolean TryGetValue<TValue>(String entry, out TValue? value);
}
