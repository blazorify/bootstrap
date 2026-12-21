using System;
using System.Threading.Tasks;

namespace Blazorify.Bootstrap.Tests.Browser;

public partial class OverlaysPage {
	private Boolean ready = false;
	private Int32 picked = 0;
	private BuiModal? modal;
	private BuiOffcanvas? panel;

	protected override async Task OnAfterRenderAsync(Boolean firstRender) {
		if (firstRender) {
			this.ready = true;

			await this.InvokeAsync(this.StateHasChanged);
		}
	}
}
