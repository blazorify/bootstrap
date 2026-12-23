using System;
using Blazorify.Bootstrap.Utilities;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	internal class BuiDropdownSharedState : SharedState<BuiDropdownSharedState> {
		private Boolean open;

		internal ElementReference? ToggleElement { get; set; }

		internal Boolean Open {
			get {
				return this.open;
			}
			set {
				this.SetProperty(ref this.open, value);
			}
		}
	}
}
