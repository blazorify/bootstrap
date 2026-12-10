using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Blazorify.Bootstrap.Masking;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// A phone number, written the way its country writes it while the visitor types, and bound in E.164.
	/// </summary>
	public partial class BuiFormPhone : BuiMaskedInputComponentBase<String> {
		private String[]? listed = null;

		/// <summary>
		/// The ISO 3166 code of the number's country, such as <c>MD</c>. Without one, a number typed with its
		/// calling code, such as <c>+373</c>, sets it.
		/// </summary>
		[Parameter]
		public String? Country { get; set; }

		[Parameter]
		public EventCallback<String?> CountryChanged { get; set; }

		/// <summary>
		/// Shows a list of countries, with flag and calling code, in front of the input.
		/// </summary>
		[Parameter]
		public Boolean CountryPicker { get; set; } = false;

		/// <summary>
		/// The countries the picker lists, in this order, such as <c>["MD", "RO", "UA"]</c>, and the only ones a number
		/// typed with its calling code may belong to: another country's number has no value. Defaults to every country.
		/// </summary>
		[Parameter]
		public String[]? Countries { get; set; }

		/// <summary>
		/// Whether a number of <see cref="Country"/> is written the way that country dials it, or with its calling code.
		/// </summary>
		[Parameter]
		public PhoneFormat Format { get; set; } = PhoneFormat.National;

		/// <summary>
		/// Everything known about the number, each time it changes.
		/// </summary>
		[Parameter]
		public EventCallback<PhoneNumber> OnPhoneChange { get; set; }

		private IReadOnlyList<Choice> Choices { get; set; } = [];

		/// <summary>
		/// Whether the number typed has the calling code of a country outside <see cref="Countries"/>.
		/// </summary>
		[BindClass("is-invalid", true)]
		private Boolean Refused { get; set; } = false;

		private Choice? Selected {
			get {
				return Phones.Find(this.Country) is { } territory ? Choice.Of(territory) : null;
			}
		}

		internal override IMask CreateMask() {
			return new PhoneMask(this.Country, this.Format, this.Mask, this.Countries);
		}

		protected override async Task OnParametersSetAsync() {
			await base.OnParametersSetAsync();

			if (this.CountryPicker && (this.Choices.Count == 0 || this.listed != this.Countries)) {
				this.listed = this.Countries;
				this.Choices = this.Countries is null
					? Phones.All.Select(Choice.Of).OrderBy(choice => choice.Name, StringComparer.CurrentCulture).ToList()
					: this.Countries.Select(Phones.Find).OfType<Phones.Territory>().Select(Choice.Of).ToList();
			}
		}

		protected override async Task HandleInput(ChangeEventArgs args) {
			await base.HandleInput(args);

			var mask = (PhoneMask)this.CurrentMask();
			var number = mask.Describe(this.Text);
			var refused = mask.IsForeign(mask.Read(this.Text));

			if (refused != this.Refused) {
				this.Refused = refused;

				await this.ApplyBindClassAttributes();
			}

			// A number typed with its calling code names its country.
			if (this.Text.TrimStart().StartsWith('+') && number.Country is not null && number.Country != this.Country) {
				this.Country = number.Country;
				this.CurrentMask();

				await this.CountryChanged.InvokeAsync(this.Country);
			}

			await this.OnPhoneChange.InvokeAsync(number);
		}

		private async Task Pick(String country) {
			var number = ((PhoneMask)this.CurrentMask()).Describe(this.Text);
			var national = number.E164 is null ? this.Text : number.E164[(Phones.Find(number.Country)!.Code.Length + 1)..];

			this.Country = country;

			await this.CountryChanged.InvokeAsync(country);
			await this.HandleText(this.CurrentMask().Write(this.CurrentMask().Read(national)));
		}

		/// <summary>
		/// A country as the picker lists it.
		/// </summary>
		private sealed record Choice(String ID, String Code, String Flag, String Name) {
			public static Choice Of(Phones.Territory territory) {
				// A flag is the country's two letters as regional indicator symbols.
				var flag = String.Concat(territory.ID.Select(letter => Char.ConvertFromUtf32(0x1F1E6 + letter - 'A')));
				var name = territory.ID;

				try {
					name = new RegionInfo(territory.ID).DisplayName;
				} catch (ArgumentException) {
				}

				return new Choice(territory.ID, territory.Code, flag, name);
			}
		}
	}
}
