using System;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Blazorify.Bootstrap {
	public partial class BuiDropdownToggle : BuiButton {
		private ElementReference element;

		[Parameter]
		public override ButtonType Type { get; set; } = ButtonType.Button;

		[Parameter]
		[BindClass("show", true)]
		public Boolean Open { get; set; } = false;

		[Parameter]
		[BindClass("dropdown-toggle", true)]
		public Boolean Caret { get; set; } = true;

		[Parameter]
		[BindClass("dropdown-toggle-split", true)]
		public Boolean Split { get; set; } = false;

		[CascadingParameter]
		internal BuiDropdownSharedState? State { get; set; }

		// The modal around this dropdown, if any: an Escape that closes the menu must not close it as well.
		[CascadingParameter]
		private BuiModal? Modal { get; set; }

		protected override async Task OnAfterRenderAsync(Boolean firstRender) {
			await base.OnAfterRenderAsync(firstRender);

			if (firstRender) {
				ArgumentNullException.ThrowIfNull(this.State);

				this.State.ToggleElement = this.element;
				this.State.OnChange(state => state.Open, open => this.Open = open);
			}
		}

		protected override async Task HandleClick(MouseEventArgs args) {
			ArgumentNullException.ThrowIfNull(this.State);

			if (this.Disabled) {
				return;
			}

			await base.HandleClick(args);

			this.State.Open = !this.State.Open;
		}

		protected async Task HandleKeypress(KeyboardEventArgs args) {
			ArgumentNullException.ThrowIfNull(this.State);

			if (args.Key == "Escape" && this.Open && !this.Disabled) {
				this.State.Open = false;
				this.Modal?.IgnoreEscape();
			}

			await this.InvokeCallerKeyDownAsync(args);
		}
	}
}
