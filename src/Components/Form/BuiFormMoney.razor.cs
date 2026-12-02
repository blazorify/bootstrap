using System;
using System.Globalization;
using Blazorify.Bootstrap.Masking;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// An amount of money, formatted while the visitor types and bound as a number.
	/// </summary>
	public partial class BuiFormMoney<T> : BuiMaskedInputComponentBase<T> {
		/// <summary>
		/// The ISO 4217 code of the currency, such as <c>USD</c>. Defaults to the culture's own.
		/// </summary>
		[Parameter]
		public String? Currency { get; set; }

		/// <summary>
		/// The culture whose separators and sign position are used, such as <c>de-DE</c>. Defaults to the current one.
		/// </summary>
		[Parameter]
		public String? Culture { get; set; }

		internal override IMask CreateMask() {
			if (String.IsNullOrEmpty(this.Mask) == false) {
				return base.CreateMask();
			}

			var culture = String.IsNullOrWhiteSpace(this.Culture) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(this.Culture);

			if (culture.IsNeutralCulture) {
				culture = CultureInfo.CreateSpecificCulture(culture.Name);
			}

			return NumberMask.ForMoney(culture, this.Currency, typeof(T));
		}
	}
}
