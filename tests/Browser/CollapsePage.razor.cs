using System;
using System.Threading.Tasks;

namespace Blazorify.Bootstrap.Tests.Browser;

public partial class CollapsePage {
	private Boolean ready = false;
	private Boolean open = false;
	private Boolean sideways = false;

	protected override async Task OnAfterRenderAsync(Boolean firstRender) {
		if (firstRender) {
			this.ready = true;

			await this.InvokeAsync(this.StateHasChanged);
		}
	}
}
