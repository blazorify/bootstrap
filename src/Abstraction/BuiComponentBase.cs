using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Blazorify.Bootstrap.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Blazorify.Bootstrap {
	public abstract class BuiComponentBase : ComponentBase {
		protected CssClass ClassList = new();

		[Parameter]
		public String? ID { get; set; }

		[Parameter]
		public String? Class { get; set; }

		[Parameter]
		public String? Style { get; set; }

		/// <summary>
		/// Attributes the component has no parameter for, such as <c>aria-*</c>, <c>data-*</c>, <c>title</c> or
		/// <c>min</c>, rendered on its main element; on a form field, on the input itself.
		/// </summary>
		[Parameter(CaptureUnmatchedValues = true)]
		public IReadOnlyDictionary<String, Object>? AdditionalAttributes { get; set; }

		[Parameter]
		[BindClass("border", Border.All)]
		[BindClass("border-top", Border.Top)]
		[BindClass("border-end", Border.End)]
		[BindClass("border-bottom", Border.Bottom)]
		[BindClass("border-start", Border.Start)]
		public Border Border { get; set; } = Border.None;

		[Parameter]
		[BindClass("rounded", Rounded.All)]
		[BindClass("rounded-top", Rounded.Top)]
		[BindClass("rounded-bottom", Rounded.Bottom)]
		[BindClass("rounded-start", Rounded.Start)]
		[BindClass("rounded-end", Rounded.End)]
		[BindClass("rounded-pill", Rounded.Pill)]
		[BindClass("rounded-circle", Rounded.Circle)]
		public Rounded Rounded { get; set; } = Rounded.None;

		[Parameter]
		public Boolean AutoFocus { get; set; } = false;

		[Parameter]
		public virtual String? Tag { get; set; }

		/// <summary>
		/// Bootstrap color mode for this component and its children, rendered as <c>data-bs-theme</c>.
		/// <see cref="ColorMode.Light"/> and <see cref="ColorMode.Dark"/> pin the mode;
		/// <c>null</c> or <see cref="ColorMode.Auto"/> inherit it from the parent element.
		/// </summary>
		[Parameter]
		public ColorMode? Theme { get; set; }

		/// <summary>
		/// The value rendered as <c>data-bs-theme</c>, or <c>null</c> to leave the attribute out.
		/// </summary>
		protected internal String? ThemeAttribute => this.Theme switch {
			ColorMode.Light => "light",
			ColorMode.Dark => "dark",
			_ => null,
		};

		protected override async Task OnParametersSetAsync() {
			await base.OnParametersSetAsync();

			await this.ApplyBindClassAttributes();
		}

		protected async Task ApplyBindClassAttributes() {
			// Rebuilt from the caller's classes each time, so a bound class never removes one the caller added
			// and a parameter that changes leaves nothing behind.
			this.ClassList = new CssClass(this.Class);

			var properties = this.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

			foreach (var property in properties) {
				var attributes = property.GetCustomAttributes(typeof(BindClassAttribute), false).Cast<BindClassAttribute>();

				foreach (var attribute in attributes) {
					var value = property.GetValue(this);
					var method = typeof(BindClassAttribute).GetMethod(nameof(BindClassAttribute.Apply))?.MakeGenericMethod(property.PropertyType);

					method?.Invoke(attribute, [this.ClassList, value]);
				}
			}

			await this.OnBindClassAppliedAsync();

			await this.InvokeAsync(StateHasChanged);
		}

		// A handler the component renders itself replaces the caller's @onkeydown on the same element, so it calls
		// that one too.
		private protected async Task InvokeCallerKeyDownAsync(KeyboardEventArgs args) {
			if (this.AdditionalAttributes?.GetValueOrDefault("onkeydown") is EventCallback<KeyboardEventArgs> callback) {
				await callback.InvokeAsync(args);
			}
		}

		protected virtual async Task OnBindClassAppliedAsync() {
			await Task.CompletedTask;
		}
	}
}
