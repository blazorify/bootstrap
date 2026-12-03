using System;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Blazorify.Bootstrap {
	public partial class BuiLink : BuiButton, IDisposable {
		private Boolean current;

		[Inject]
		private NavigationManager? navigationManager { get; set; }

		[Parameter]
		public String? Href { get; set; }

		[Parameter]
		public String? Target { get; set; }

		[Parameter]
		public String? Rel { get; set; }

		[Parameter]
		[BindClass("text-decoration-none", TextDecoration.None)]
		[BindClass("text-decoration-underline", TextDecoration.Underline)]
		[BindClass("text-decoration-line-through", TextDecoration.LineThrough)]
		public TextDecoration Decoration { get; set; } = TextDecoration.Unset;

		protected override void OnInitialized() {
			ArgumentNullException.ThrowIfNull(this.navigationManager);

			base.OnInitialized();

			this.navigationManager.LocationChanged += this.HandleLocationChanged;
		}

		protected override async Task OnParametersSetAsync() {
			this.current = this.IsCurrent();

			await base.OnParametersSetAsync();
		}

		protected override async Task OnBindClassAppliedAsync() {
			await base.OnBindClassAppliedAsync();

			if (this.current) {
				this.ClassList.Add("active");
			}
		}

		public void Dispose() {
			if (this.navigationManager is not null) {
				this.navigationManager.LocationChanged -= this.HandleLocationChanged;
			}
		}

		private void HandleLocationChanged(Object? sender, LocationChangedEventArgs args) {
			_ = this.InvokeAsync(async () => {
				this.current = this.IsCurrent();

				await this.ApplyBindClassAttributes();
			});
		}

		private Boolean IsCurrent() {
			ArgumentNullException.ThrowIfNull(this.navigationManager);

			if (String.IsNullOrEmpty(this.Href)) {
				return false;
			}

			var currentPath = this.navigationManager.ToAbsoluteUri(this.navigationManager.Uri).AbsolutePath;
			var targetPath = this.navigationManager.ToAbsoluteUri(this.Href).AbsolutePath;

			return currentPath.Equals(targetPath, StringComparison.OrdinalIgnoreCase);
		}
	}
}
