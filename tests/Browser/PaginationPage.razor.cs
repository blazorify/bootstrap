using System;
using System.Threading.Tasks;

namespace Blazorify.Bootstrap.Tests.Browser;

public partial class PaginationPage {
	private Boolean ready = false;
	private Int32 number = 10;

	protected override async Task OnAfterRenderAsync(Boolean firstRender) {
		if (firstRender) {
			this.ready = true;

			await this.InvokeAsync(this.StateHasChanged);
		}
	}
}
