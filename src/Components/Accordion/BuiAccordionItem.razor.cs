using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// One panel of a <see cref="BuiAccordion"/>: a header button and the content it opens.
	/// </summary>
	public partial class BuiAccordionItem : BuiContentComponentBase, IDisposable {
		private readonly String panelID = $"{Guid.NewGuid()}";
		private Boolean declaredOpen = false;
		private Boolean open = false;

		[CascadingParameter]
		private BuiAccordion? Accordion { get; set; }

		/// <summary>
		/// The text on the item's button.
		/// </summary>
		[Parameter]
		public String? Header { get; set; }

		/// <summary>
		/// Opens the item from the start. A later change opens or closes it, whatever the visitor did since.
		/// </summary>
		[Parameter]
		public Boolean Open { get; set; } = false;

		protected override void OnInitialized() {
			ArgumentNullException.ThrowIfNull(this.Accordion);

			base.OnInitialized();

			// Several items may be open from the start, as in Bootstrap; only opening one later closes the others.
			this.declaredOpen = this.Open;
			this.open = this.Open;

			this.Accordion.AddItem(this);
		}

		protected override async Task OnParametersSetAsync() {
			// A parent renders its Open again on every render; only a change in it overrides the visitor's clicks.
			if (this.Open != this.declaredOpen) {
				this.declaredOpen = this.Open;

				await this.SetOpen(this.Open);
			}

			await base.OnParametersSetAsync();
		}

		public void Dispose() {
			this.Accordion?.RemoveItem(this);
		}

		internal async Task SetOpen(Boolean open) {
			ArgumentNullException.ThrowIfNull(this.Accordion);

			if (this.open == open) {
				return;
			}

			this.open = open;

			if (open) {
				await this.Accordion.CloseOthers(this);
			}

			await this.InvokeAsync(this.StateHasChanged);
		}
	}
}
