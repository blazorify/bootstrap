using System;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Blazorify.Bootstrap {
	public partial class BuiModal : BuiContentComponentBase, IAsyncDisposable {
		// A modal shown from code brings its own backdrop; BuiModalProvider draws the one for the service's modals.
		private Boolean backdrop;
		private Boolean locked;
		private ElementReference element;
		private Boolean bouncing = false;
		private Boolean escapeIgnored = false;
		private Boolean declaredShown = false;
		private Boolean shown = false;

		// Set for the modals BuiModalProvider renders; a modal rendered in place with Shown is part of the page.
		[CascadingParameter(Name = "BuiModalProvider")]
		private Boolean FromProvider { get; set; }

		[Inject]
		private IJSRuntime? jsRuntime { get; set; }

		[Inject]
		private BuiModalService? modalService { get; set; }

		[Parameter]
		public Boolean Fullscreen { get; set; } = false;

		[Parameter]
		public Boolean Scrollable { get; set; } = false;

		[Parameter]
		public Boolean Centered { get; set; } = false;

		[Parameter]
		public Size Size { get; set; } = Size.Normal;

		/// <summary>
		/// A backdrop click keeps the modal open and bounces it instead of closing it, as Bootstrap's
		/// <c>data-bs-backdrop="static"</c>.
		/// </summary>
		[Parameter]
		public Boolean StaticBackdrop { get; set; } = false;

		/// <summary>
		/// Escape closes the modal; false leaves it open, as Bootstrap's <c>data-bs-keyboard="false"</c>.
		/// </summary>
		[Parameter]
		public Boolean Keyboard { get; set; } = true;

		[Parameter]
		public RenderFragment<BuiModalHeader>? Header { get; set; }

		[Parameter]
		public RenderFragment<BuiModalBody>? Body { get; set; }

		[Parameter]
		public RenderFragment<BuiModalFooter>? Footer { get; set; }

		[Parameter]
		[BindClass("fade", true)]
		public Boolean Fade { get; set; } = true;

		[Parameter]
		[BindClass("show", true)]
		public Boolean Shown { get; set; } = false;

		[Parameter]
		public EventCallback<Object?> OnShow { get; set; }

		[Parameter]
		public EventCallback<Object?> OnHide { get; set; }

		[Parameter]
		public EventCallback<Object?> OnClose { get; set; }

		public event EventHandler<Object?>? Hidden;

		public event EventHandler<Object?>? Closed;

		protected override async Task OnParametersSetAsync() {
			ArgumentNullException.ThrowIfNull(this.jsRuntime);

			// A parent renders its Shown again on every render; only a change in it overrides Show or Hide since.
			if (this.Shown == this.declaredShown) {
				this.Shown = this.shown;
			} else {
				this.declaredShown = this.Shown;
				this.shown = this.Shown;
			}

			await base.OnParametersSetAsync();
		}

		protected override async Task OnAfterRenderAsync(Boolean firstRender) {
			ArgumentNullException.ThrowIfNull(this.jsRuntime);

			await base.OnAfterRenderAsync(firstRender);

			var overlay = this.Shown && (this.backdrop || this.FromProvider);

			if (overlay != this.locked) {
				this.locked = overlay;

				await this.jsRuntime.InvokeAsync<IJSObjectReference>("import", "./_blazorify/bootstrap/scripts.js");
				await this.jsRuntime.InvokeVoidAsync(this.locked ? "Blazorify.lockScroll" : "Blazorify.unlockScroll");

				// Bootstrap focuses the modal it shows, so Escape reaches it.
				if (this.locked) {
					await this.element.FocusAsync();
				}
			}
		}

		// The dialog stops its own clicks, so a click that gets here landed on the backdrop around it.
		private async Task HandleBackdropClick() {
			if (!this.locked) {
				return;
			}

			if (!this.StaticBackdrop) {
				await this.Close();

				return;
			}

			if (!this.bouncing) {
				this.bouncing = true;
				this.StateHasChanged();

				// Bootstrap's modal transition takes 0.3s; the bounce lasts as long.
				await Task.Delay(300);

				this.bouncing = false;
				this.StateHasChanged();
			}
		}

		// Called by a component inside the modal that used an Escape itself. The same key press reaches the modal
		// next, after the components inside it.
		internal void IgnoreEscape() {
			this.escapeIgnored = true;
		}

		private async Task HandleKeyDown(KeyboardEventArgs args) {
			var ignored = this.escapeIgnored;

			// Good for one key press only, so the next Escape closes the modal.
			this.escapeIgnored = false;

			if (this.locked && this.Keyboard && args.Key == "Escape" && !ignored) {
				await this.Close();
			}
		}

		public async ValueTask DisposeAsync() {
			if (this.locked && this.jsRuntime is not null) {
				try {
					await this.jsRuntime.InvokeVoidAsync("Blazorify.unlockScroll");
				} catch (JSDisconnectedException) {
				}
			}
		}

		public async Task Show() {
			// TODO: Ensure to respect bootstrap's transition effects

			// TODO: Remove .modal-open to the <body>
			//await this.jsRuntime!.InvokeAsync<Window>(window => window.document.body.classList.add("modal-open"));

			this.Shown = true;
			this.shown = true;
			this.backdrop = true;

			// TODO: implement OnShown event

			await this.OnShow.InvokeAsync();

			await this.ApplyBindClassAttributes();
		}

		public async Task Hide(Object? payload = null) {
			// TODO: Ensure to respect bootstrap's transition effects

			this.Shown = false;
			this.shown = false;
			this.backdrop = false;

			// TODO: Remove .modal-open to the <body>
			//await this.jsRuntime!.InvokeAsync<Window>(window => window.document.body.classList.re("modal-open"));

			// TODO: implement OnHidden event

			await this.OnHide.InvokeAsync(payload);

			this.Hidden?.Invoke(this, payload);

			await this.ApplyBindClassAttributes();
		}

		public async Task Close(Object? payload = null) {
			ArgumentNullException.ThrowIfNull(this.modalService);

			await this.Hide(payload);

			await this.modalService.Close(this);

			this.Closed?.Invoke(this, payload);

			await this.InvokeAsync(this.StateHasChanged);
		}
	}
}
