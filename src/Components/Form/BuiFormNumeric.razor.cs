using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// A number input. The browser sends and expects invariant numbers whatever the page's language,
	/// so the value is read and written in the invariant culture.
	/// </summary>
	public partial class BuiFormNumeric<T> : BuiInputComponentBase<T> {
		private String? Text {
			get {
				return BindConverter.FormatValue(this.Value, CultureInfo.InvariantCulture)?.ToString();
			}
		}

		protected override async Task HandleChange(ChangeEventArgs args) {
			if (BindConverter.TryConvertTo<T>(args.Value, CultureInfo.InvariantCulture, out var value)) {
				this.Value = value;

				await this.ValueChanged.InvokeAsync(value);
				await this.OnChange.InvokeAsync(value);
			}
		}

		protected override async Task HandleInput(ChangeEventArgs args) {
			if (BindConverter.TryConvertTo<T>(args.Value, CultureInfo.InvariantCulture, out var value)) {
				this.Value = value;

				await this.ValueChanged.InvokeAsync(value);
				await this.OnInput.InvokeAsync(value);
			}
		}
	}
}
