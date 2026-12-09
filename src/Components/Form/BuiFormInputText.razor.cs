using System;
using System.Globalization;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	public partial class BuiFormInputText<T> : BuiInputComponentBase<T> {
		/// <summary>
		/// The input's HTML type. Left unset, it follows <typeparamref name="T"/>: a date, a time, a date and time,
		/// a number, or text. A colour input also gets Bootstrap's <c>form-control-color</c>.
		/// </summary>
		[Parameter]
		[BindClass("form-control-color", InputType.Color)]
		public InputType? Type { get; set; }

		private InputType EffectiveType {
			get {
				return this.Type ?? (Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)) switch {
					var type when type == typeof(DateOnly) => InputType.Date,
					var type when type == typeof(TimeOnly) => InputType.Time,
					var type when type == typeof(DateTime) || type == typeof(DateTimeOffset) => InputType.DateTimeLocal,
					var type when type == typeof(Int16) || type == typeof(Int32) || type == typeof(Int64)
						|| type == typeof(UInt16) || type == typeof(UInt32) || type == typeof(UInt64) || type == typeof(Byte)
						|| type == typeof(Single) || type == typeof(Double) || type == typeof(Decimal) => InputType.Number,
					_ => InputType.Text,
				};
			}
		}

		// Dates, times and numbers are sent and expected in the browser's invariant formats, whatever the server's culture.
		private Boolean IsInvariant {
			get {
				return this.EffectiveType is InputType.Date or InputType.Time or InputType.DateTimeLocal or InputType.Number;
			}
		}

		private String TypeAttribute {
			get {
				return this.EffectiveType switch {
					InputType.DateTimeLocal => "datetime-local",
					var type => type.ToString().ToLowerInvariant(),
				};
			}
		}

		private Object? ValueAttribute {
			get {
				return this.Value switch {
					DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
					TimeOnly time => time.ToString("HH:mm", CultureInfo.InvariantCulture),
					DateTime moment when this.EffectiveType == InputType.Date => moment.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
					DateTime moment when this.EffectiveType == InputType.DateTimeLocal => moment.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
					DateTimeOffset moment when this.EffectiveType == InputType.DateTimeLocal => moment.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
					_ when this.IsInvariant => BindConverter.FormatValue(this.Value, CultureInfo.InvariantCulture),
					_ => this.Value,
				};
			}
		}

		protected override async Task HandleChange(ChangeEventArgs args) {
			if (!this.IsInvariant) {
				await base.HandleChange(args);

				return;
			}

			if (BindConverter.TryConvertTo<T>(args.Value, CultureInfo.InvariantCulture, out var value)) {
				this.Value = value;

				await this.ValueChanged.InvokeAsync(value);
				await this.OnChange.InvokeAsync(value);
			}
		}

		protected override async Task HandleInput(ChangeEventArgs args) {
			if (!this.IsInvariant) {
				await base.HandleInput(args);

				return;
			}

			if (BindConverter.TryConvertTo<T>(args.Value, CultureInfo.InvariantCulture, out var value)) {
				this.Value = value;

				await this.ValueChanged.InvokeAsync(value);
				await this.OnInput.InvokeAsync(value);
			}
		}
	}
}
