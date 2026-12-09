using System;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	public partial class BuiTab : BuiContentComponentBase {
		private Boolean declaredActive = false;
		private Boolean active = false;

		[CascadingParameter]
		private BuiTabs? Tabs { get; set; }

		[Parameter]
		public String? Header { get; set; }

		[Parameter]
		[BindClass("show active", true)]
		public Boolean Active { get; set; } = false;

		protected override async Task OnInitializedAsync() {
			ArgumentNullException.ThrowIfNull(this.Tabs);

			await base.OnInitializedAsync();

			await this.Tabs.AddTab(this);
		}

		protected override async Task OnParametersSetAsync() {
			// BuiTabs re-renders its tabs on every switch, which hands each one its Active from the markup again.
			// Only a change in the markup's value overrides the tab chosen since.
			if (this.Active == this.declaredActive) {
				this.Active = this.active;
			} else {
				this.declaredActive = this.Active;
				this.active = this.Active;
			}

			await base.OnParametersSetAsync();
		}

		public async Task SetActive(Boolean active) {
			if (this.Active != active) {
				this.Active = active;
				this.active = active;

				await this.InvokeAsync(this.StateHasChanged);
			}
		}

		public String GetClassList() {
			return this.ClassList.ToString();
		}
	}
}
