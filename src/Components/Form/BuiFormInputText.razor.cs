using System;
using System.Globalization;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	public partial class BuiFormInputText<T> : BuiInputComponentBase<T> {
		/// <summary>
		/// The input's HTML type. A colour input also gets Bootstrap's <c>form-control-color</c>.
		/// </summary>
		[Parameter]
		[BindClass("form-control-color", InputType.Color)]
		public InputType Type { get; set; } = InputType.Text;

		private String TypeAttribute {
			get {
				return this.Type switch {
					InputType.DateTimeLocal => "datetime-local",
					_ => this.Type.ToString().ToLowerInvariant(),
				};
			}
		}

		// Date and time inputs only accept their own invariant formats, whatever the server's culture.
		private Object? ValueAttribute {
			get {
				return this.Value switch {
					DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
					TimeOnly time => time.ToString("HH:mm", CultureInfo.InvariantCulture),
					DateTime moment when this.Type == InputType.DateTimeLocal => moment.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
					DateTime moment when this.Type == InputType.Date => moment.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
					_ => this.Value,
				};
			}
		}
	}
}
