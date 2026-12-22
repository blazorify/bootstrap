using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// A stack of <see cref="BuiAccordionItem"/> panels, where opening one closes the others.
	/// </summary>
	public partial class BuiAccordion : BuiContentComponentBase {
		private readonly List<BuiAccordionItem> items = [];

		/// <summary>
		/// Drops the outer borders and rounded corners, so the accordion sits edge to edge in its parent.
		/// </summary>
		[Parameter]
		[BindClass("accordion-flush", true)]
		public Boolean Flush { get; set; } = false;

		/// <summary>
		/// Leaves the other items open when one opens.
		/// </summary>
		[Parameter]
		public Boolean AlwaysOpen { get; set; } = false;

		/// <summary>
		/// The heading element around every item's button, <c>h2</c> to <c>h6</c>, to fit the page's outline.
		/// </summary>
		[Parameter]
		public String HeaderTag { get; set; } = "h2";

		internal void AddItem(BuiAccordionItem item) {
			this.items.Add(item);
		}

		internal void RemoveItem(BuiAccordionItem item) {
			this.items.Remove(item);
		}

		internal async Task CloseOthers(BuiAccordionItem opened) {
			if (this.AlwaysOpen) {
				return;
			}

			foreach (var item in this.items) {
				if (item != opened) {
					await item.SetOpen(false);
				}
			}
		}
	}
}
