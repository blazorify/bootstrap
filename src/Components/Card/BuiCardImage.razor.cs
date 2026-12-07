using System;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	public partial class BuiCardImage : BuiImage {
		[Parameter]
		[BindClass("card-img-top", Placement.Top)]
		[BindClass("card-img-bottom", Placement.Bottom)]
		public Placement Placement { get; set; }
	}
}
