using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Bootstrap {
	public partial class BuiText : BuiContentComponentBase {
		public override String? Tag { get; set; } = "p";

		private void RenderElement(RenderTreeBuilder builder) {
			builder.OpenElement(0, String.IsNullOrWhiteSpace(this.Tag) ? "p" : this.Tag);
			builder.AddAttribute(1, "id", this.ID);
			builder.AddAttribute(2, "class", this.ClassList.ToString());
			builder.AddAttribute(3, "data-bs-theme", this.ThemeAttribute);
			builder.AddAttribute(4, "style", this.Style);
			builder.AddContent(5, this.ChildContent);
			builder.CloseElement();
		}
	}
}
