using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Blazorify.Bootstrap {
	public partial class BuiImage : BuiContentComponentBase {
		private String? source = String.Empty;

		protected Boolean IsLoading { get; private set; } = true;

		protected Boolean HasLoadingError { get; private set; } = false;

		[Parameter]
		[EditorRequired]
		public String? Source { get; set; }

		[Parameter]
		public RenderFragment? BuiImageFallback { get; set; }

		[Parameter]
		public RenderFragment? BuiImagePlaceholder { get; set; }

		[Parameter]
		public String? Alt { get; set; }

		[Parameter]
		public Func<ProgressEventArgs, Task>? OnLoad { get; set; } = null;

		[Parameter]
		public Func<ErrorEventArgs, Task>? OnError { get; set; } = null;

		protected override async Task OnParametersSetAsync() {
			await base.OnParametersSetAsync();

			// Check if source has been changed
			if (this.source != this.Source) {
				this.IsLoading = true;
				this.HasLoadingError = false;
			}

			this.source = this.Source;
		}

		// TODO: Handle loadstart and loadend
		protected async Task HandleLoad(ProgressEventArgs e) {
			this.IsLoading = false;

			if (this.OnLoad != null) {
				await this.OnLoad.Invoke(e);
			}
		}

		protected async Task HandleError(ErrorEventArgs e) {
			this.HasLoadingError = true;
			this.IsLoading = false;

			if (this.OnError != null) {
				await this.OnError.Invoke(e);
			}
		}
	}
}
