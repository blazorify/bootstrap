using System;
using System.Globalization;
using System.Threading.Tasks;

namespace Blazorify.Bootstrap.Tests.Browser;

public partial class MaskingPage {
	private Boolean ready = false;
	private Int32 changes = 0;
	private Decimal? us = null;
	private Decimal? de = null;
	private Decimal zero = 0m;
	private String? phone = null;
	private String? md = null;
	private String? mdInternational = null;
	private String? anywhere = null;
	private String? anywhereCountry = null;
	private String? limited = null;
	private String? limitedCountry = null;
	private String? plate = null;
	private String? intl = null;
	private Decimal? swap = 1234.5m;
	private String swapCulture = "en-US";
	private Decimal? yen = 1234.5m;

	protected override async Task OnAfterRenderAsync(Boolean firstRender) {
		if (firstRender) {
			// The inputs load their script after their first render.
			await Task.Delay(500);

			this.ready = true;

			await this.InvokeAsync(this.StateHasChanged);
		}
	}

	private void SwapCulture() {
		this.swapCulture = "de-DE";
	}

	private static String Show(Decimal? value) {
		return value is null ? "null" : value.Value.ToString(CultureInfo.InvariantCulture);
	}
}
