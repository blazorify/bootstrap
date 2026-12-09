using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Bootstrap {
	public partial class BuiText : BuiContentComponentBase {
		public override String? Tag { get; set; } = "p";

		private void RenderElement(RenderTreeBuilder builder) {
			builder.OpenElement(0, String.IsNullOrWhiteSpace(this.Tag) ? "p" : this.Tag);
			builder.AddMultipleAttributes(1, this.AdditionalAttributes);
			builder.AddAttribute(2, "id", this.ID);
			builder.AddAttribute(3, "class", this.ClassList.ToString());
			builder.AddAttribute(4, "data-bs-theme", this.ThemeAttribute);
			builder.AddAttribute(5, "style", this.Style);
			builder.AddContent(6, this.ChildContent);
			builder.CloseElement();
		}
	}
}
