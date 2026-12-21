using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Blazorify.Bootstrap {
	public partial class BuiCollapse : BuiContentComponentBase {
		private ElementReference element;
		private Boolean open = false;

		// What is rendered: it follows Open once the slide has ended, so a render never cuts the slide short.
		private Boolean shown = false;

		[Inject]
		private IJSRuntime? jsRuntime { get; set; }

		/// <summary>
		/// Shows the content; a change slides it open or shut.
		/// </summary>
		[Parameter]
		public Boolean Open { get; set; } = false;

		protected override void OnInitialized() {
			base.OnInitialized();

			this.open = this.Open;
			this.shown = this.Open;
		}

		protected override async Task OnAfterRenderAsync(Boolean firstRender) {
			ArgumentNullException.ThrowIfNull(this.jsRuntime);

			await base.OnAfterRenderAsync(firstRender);

			if (this.Open == this.open) {
				return;
			}

			var open = this.Open;

			this.open = open;

			try {
				await this.jsRuntime.InvokeAsync<IJSObjectReference>("import", "./_blazorify/bootstrap/scripts.js");

				var replaced = await this.jsRuntime.InvokeAsync<Boolean>("Blazorify.slide", this.element, open);

				if (!replaced && this.open == open) {
					this.shown = open;

					await this.InvokeAsync(this.StateHasChanged);
				}
			} catch (JSDisconnectedException) {
			}
		}
	}
}
