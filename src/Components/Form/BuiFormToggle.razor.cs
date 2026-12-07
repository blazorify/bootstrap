using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	public partial class BuiFormToggle<T> : BuiInputComponentBase<T> {
		// Radios group by name, so a toggle without Name or ID still needs one of its own.
		private readonly String key = $"bui-toggle-{Guid.NewGuid():N}";

		[Parameter]
		[EditorRequired]
		public IEnumerable<T> Items { get; set; } = [];

		[Parameter]
		public Func<T, Object?>? OptionValue { get; set; } = null;

		[Parameter]
		public Func<T, Object?>? OptionLabel { get; set; } = null;

		private String Group {
			get {
				return String.IsNullOrEmpty(this.Name) ? this.ID ?? this.key : this.Name;
			}
		}

		protected override async Task HandleChange(ChangeEventArgs args) {
			var selectedItem = this.Items.FirstOrDefault(item => {
				return this.ValueOf(item).Equals(args.Value);
			});

			this.Value = selectedItem;

			await this.ValueChanged.InvokeAsync(selectedItem);
			await this.OnChange.InvokeAsync(selectedItem);
		}

		private String ValueOf(T item) {
			return $"{(this.OptionValue is null ? item : this.OptionValue.Invoke(item))}";
		}
	}
}
