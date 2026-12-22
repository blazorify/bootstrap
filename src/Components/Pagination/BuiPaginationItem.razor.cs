using System;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// One entry of a <see cref="BuiPagination"/>: a link when <see cref="Href"/> is set, a button when it is not.
	/// </summary>
	public partial class BuiPaginationItem : BuiContentComponentBase {
		/// <summary>
		/// The address the item leads to.
		/// </summary>
		[Parameter]
		public String? Href { get; set; }

		/// <summary>
		/// Marks the page the visitor is on. It is never worked out from the address, because pages of a list
		/// often differ only in the query.
		/// </summary>
		[Parameter]
		[BindClass("active", true)]
		public Boolean Active { get; set; } = false;

		/// <summary>
		/// Greys the item out; it neither fires nor navigates.
		/// </summary>
		[Parameter]
		[BindClass("disabled", true)]
		public Boolean Disabled { get; set; } = false;

		/// <summary>
		/// Raised by a click, unless the item is disabled.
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
