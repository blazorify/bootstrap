using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	public partial class BuiFormAutoComplete<T> : BuiInputComponentBase<T> {
		// The input finds its suggestions by the datalist's id, so one without an ID still needs one of its own.
		private readonly String key = $"bui-autocomplete-{Guid.NewGuid():N}";

		[Parameter]
		[EditorRequired]
		public IEnumerable<T> Items { get; set; } = [];

		[Parameter]
		[EditorRequired]
		public Func<T, Object?>? OptionValue { get; set; } = null;

		[Parameter]
		[EditorRequired]
		public Func<T, Object?>? OptionLabel { get; set; } = null;

		private String List {
			get {
				return $"{this.ID ?? this.key}_DataList";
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
