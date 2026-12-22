using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// Bootstrap's close button. Screen readers say "Close" unless an <c>aria-label</c> is passed.
	/// </summary>
	public partial class BuiCloseButton : BuiComponentBase {
		/// <summary>
		/// Fades the button and stops it from firing.
		/// </summary>
		[Parameter]
		public Boolean Disabled { get; set; } = false;

		/// <summary>
		/// Raised by a click, unless the button is disabled.
		/// </summary>
		[Parameter]
		public EventCallback<MouseEventArgs> OnClick { get; set; }

		private async Task HandleClick(MouseEventArgs args) {
			if (!this.Disabled) {
				await this.OnClick.InvokeAsync(args);
			}
		}
	}
}
