using System;

namespace Blazorify.Bootstrap;

/// <summary>
/// Everything known about the number in a phone field.
/// </summary>
public sealed class PhoneNumber {
	/// <summary>
	/// The digits the visitor typed, and a leading <c>+</c> if they typed one, such as <c>069123456</c>.
	/// </summary>
	public String Typed { get; init; } = String.Empty;

	/// <summary>
	/// The text the field shows.
	/// </summary>
	public String Formatted { get; init; } = String.Empty;

	/// <summary>
	/// The number written the way its country dials it, such as <c>069 123 456</c>.
	/// </summary>
	public String National { get; init; } = String.Empty;

	/// <summary>
	/// The number written for dialling from abroad, such as <c>+373 69 123 456</c>.
	/// </summary>
	public String International { get; init; } = String.Empty;

	/// <summary>
	/// The number in E.164, such as <c>+37369123456</c>, or <c>null</c> while its country is unknown.
	/// </summary>
	public String? E164 { get; init; }

	/// <summary>
	/// The ISO 3166 code of the number's country, such as <c>MD</c>, or <c>null</c> while it is unknown.
	/// </summary>
	public String? Country { get; init; }

	/// <summary>
	/// Whether the number is complete and is one its country uses.
	/// </summary>
	public Boolean IsValid { get; init; }
}
