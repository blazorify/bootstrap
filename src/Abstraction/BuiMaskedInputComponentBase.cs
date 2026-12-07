using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Masking;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// An input that formats itself while the visitor types, and binds what they entered without the formatting.
	/// </summary>
	public abstract class BuiMaskedInputComponentBase<TValue> : BuiInputComponentBase<TValue>, IAsyncDisposable {
		private IMask? mask = null;
		private String maskOptions = String.Empty;
		private String attachedOptions = String.Empty;
		private IJSObjectReference? module = null;
		private IJSObjectReference? attachment = null;
		private Boolean disposed = false;

		[Inject]
		private IJSRuntime jsRuntime { get; set; } = default!;

		[Inject]
		private ILoggerFactory loggerFactory { get; set; } = default!;

		/// <summary>
		/// The pattern to type into: <c>0</c>, <c>9</c> or <c>#</c> is a digit, <c>L</c> or <c>?</c> a letter,
		/// <c>A</c> or <c>a</c> either. Anything else is shown as it is, and <c>\</c> shows the next character as it is.
		/// </summary>
		[Parameter]
		public virtual String Mask { get; set; } = String.Empty;

		/// <summary>
		/// The text as displayed, for reading through <c>@bind-MaskedValue</c>.
		/// </summary>
		[Parameter]
		public String MaskedValue { get; set; } = String.Empty;

		[Parameter]
		public EventCallback<String> MaskedValueChanged { get; set; }

		/// <summary>
		/// Has no effect.
		/// </summary>
		[Parameter]
		[Obsolete("Has no effect: Value is always without the mask, and MaskedValue always with it.")]
		public Boolean AutoUnmask { get; set; } = false;

		/// <summary>
		/// Has no effect.
		/// </summary>
		[Parameter]
		[Obsolete("Has no effect: characters that do not fit the mask are never shown.")]
		public Boolean ConformToMask { get; set; } = true;

		/// <summary>
		/// The text the input shows.
		/// </summary>
		protected String Text { get; private set; } = String.Empty;

		/// <summary>
		/// The input element, for the script that formats while typing.
		/// </summary>
		protected ElementReference InputElement { get; set; }

		internal virtual IMask CreateMask() {
			return new PatternMask(this.Mask);
		}

		/// <summary>
		/// The mask for the parameters as they are now, which a field may have changed itself, such as a phone
		/// field taking the country of the calling code typed into it.
		/// </summary>
		internal IMask CurrentMask() {
			var mask = this.CreateMask();
			var maskOptions = JsonSerializer.Serialize(mask.Options);

			if (this.mask is null || this.maskOptions != maskOptions) {
				this.mask = mask;
				this.maskOptions = maskOptions;
			}

			return this.mask;
		}

		protected override async Task OnParametersSetAsync() {
			await base.OnParametersSetAsync();

			var mask = this.CreateMask();
			var maskOptions = JsonSerializer.Serialize(mask.Options);
			var changed = this.mask is null || this.maskOptions != maskOptions;

			this.mask = mask;
			this.maskOptions = maskOptions;

			// A text that already stands for the value is what the visitor is typing, such as "$1." for 1.
			if (changed || this.Holds(this.Value) == false) {
				this.Text = mask.Write(mask.FromValue(this.Value));
			}

			await this.UpdateMaskedValue();
		}

		protected override async Task OnAfterRenderAsync(Boolean firstRender) {
			await base.OnAfterRenderAsync(firstRender);

			if (this.maskOptions == this.attachedOptions || this.disposed) {
				return;
			}

			try {
				if (firstRender) {
					this.attachedOptions = this.maskOptions;
					this.module = await this.jsRuntime.InvokeAsync<IJSObjectReference>("import", "./_blazorify/bootstrap/masking.js");
					this.attachment = await this.module.InvokeAsync<IJSObjectReference>("attach", this.InputElement, this.attachedOptions);

					if (this.disposed) {
						await this.DisposeScript();
					} else if (this.maskOptions != this.attachedOptions) {
						this.attachedOptions = this.maskOptions;

						await this.attachment.InvokeVoidAsync("update", this.attachedOptions);
					}
				} else if (this.attachment is not null) {
					this.attachedOptions = this.maskOptions;

					await this.attachment.InvokeVoidAsync("update", this.attachedOptions);
				}
			} catch (JSDisconnectedException) {
			} catch (JSException ex) {
				// The input still formats, one server round trip behind the visitor.
				this.loggerFactory.CreateLogger(this.GetType()).LogWarning(ex, "The masking script could not be loaded; is UseBlazorify() called?");
			}
		}

		protected Task HandleText(String? text) {
			return this.HandleInput(new ChangeEventArgs { Value = text });
		}

		protected override async Task HandleInput(ChangeEventArgs args) {
			if (await this.Apply($"{args.Value}")) {
				await this.OnInput.InvokeAsync(this.Value);
			}
		}

		protected override async Task HandleChange(ChangeEventArgs args) {
			var mask = this.CurrentMask();

			if (this.Text != $"{args.Value}") {
				await this.Apply($"{args.Value}");
			}

			this.Text = mask.Write(mask.Complete(mask.Read(this.Text, this.Text)));

			await this.UpdateMaskedValue();
			await this.OnChange.InvokeAsync(this.Value);
		}

		private async Task<Boolean> Apply(String text) {
			var mask = this.CurrentMask();
			var entry = mask.Read(text, this.Text);

			if (mask.TryGetValue<TValue>(entry, out var value) == false) {
				return false;
			}

			this.Text = mask.Write(entry);

			if (EqualityComparer<TValue?>.Default.Equals(value, this.Value) == false) {
				this.Value = value;

				await this.ValueChanged.InvokeAsync(value);
			}

			await this.UpdateMaskedValue();

			return true;
		}

		private Boolean Holds(TValue? value) {
			return this.mask is not null
				&& this.mask.TryGetValue<TValue>(this.mask.Read(this.Text, this.Text), out var held)
				&& EqualityComparer<TValue?>.Default.Equals(held, value);
		}

		private async Task UpdateMaskedValue() {
			if (this.MaskedValue != this.Text) {
				this.MaskedValue = this.Text;

				await this.MaskedValueChanged.InvokeAsync(this.Text);
			}
		}

		private async Task DisposeScript() {
			try {
				if (this.attachment is not null) {
					await this.attachment.InvokeVoidAsync("dispose");
					await this.attachment.DisposeAsync();
				}

				if (this.module is not null) {
					await this.module.DisposeAsync();
				}
			} catch (JSDisconnectedException) {
			} catch (JSException) {
			}

			this.attachment = null;
			this.module = null;
		}

		public async ValueTask DisposeAsync() {
			this.disposed = true;

			await this.DisposeScript();

			GC.SuppressFinalize(this);
		}
	}
}
