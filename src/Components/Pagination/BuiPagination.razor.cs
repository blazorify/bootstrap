using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// Bootstrap's pagination: it draws the pages itself from <see cref="PageCount"/>, or holds the
	/// <see cref="BuiPaginationItem"/> entries written inside it.
	/// </summary>
	public partial class BuiPagination : BuiContentComponentBase {
		private const String WideOnly = "d-none d-sm-block";
		private const String PhoneOnly = "d-sm-none";

		// Page as given may lie past the end, when a filter has just shortened the list.
		private Int32 current {
			get {
				return Math.Clamp(this.Page, 1, Math.Max(1, this.PageCount));
			}
		}

		/// <summary>
		/// The current page, counted from 1.
		/// </summary>
		[Parameter]
		public Int32 Page { get; set; } = 1;

		/// <summary>
		/// Raised with the page the visitor chose.
		/// </summary>
		[Parameter]
		public EventCallback<Int32> PageChanged { get; set; }

		/// <summary>
		/// How many pages there are. Above 7, the pages far from the current one are shortened to an ellipsis; a phone
		/// shows only the first, the current and the last page above 5.
		/// Leave it out to write the items yourself.
		/// </summary>
		[Parameter]
		public Int32 PageCount { get; set; } = 0;

		/// <summary>
		/// <see cref="Bootstrap.Size.Small"/> or <see cref="Bootstrap.Size.Large"/>, which is drawn at the normal size on
		/// a phone.
		/// </summary>
		[Parameter]
		[BindClass("pagination-sm", Bootstrap.Size.Small)]
		[BindClass("pagination-lg", Bootstrap.Size.Large)]
		public Size? Size { get; set; }

		/// <summary>
		/// Where the items sit in the row; at its start when left out.
		/// </summary>
		[Parameter]
		[BindClass("justify-content-start", Justify.Start)]
		[BindClass("justify-content-end", Justify.End)]
		[BindClass("justify-content-center", Justify.Center)]
		[BindClass("justify-content-between", Justify.Between)]
		[BindClass("justify-content-around", Justify.Around)]
		[BindClass("justify-content-evenly", Justify.Evenly)]
		public Justify Justify { get; set; }

		private async Task GoTo(Int32 page) {
			if (page == this.current) {
				return;
			}

			this.Page = page;

			await this.PageChanged.InvokeAsync(page);
		}

		// The pages to draw with the classes that keep some of them to one kind of screen: a phone leaves out the
		// neighbours of the current page, or the arrows would not fit beside them. An ellipsis has a negative number.
		private List<(Int32 Number, String? Class)> GetItems() {
			var shortened = this.PageCount > 7;
			var shortenedOnPhone = this.PageCount > 5;
			var items = new List<(Int32 Number, String? Class)> { (1, null) };

			// An ellipsis that hides a single page takes the room the page itself would, so a wide screen shows the page.
			var skipsBefore = shortened && this.current > 4;
			var skipsAfter = shortened && this.current < this.PageCount - 3;

			if (skipsBefore) {
				items.Add((-1, WideOnly));
			}

			if (shortenedOnPhone && this.current > 2) {
				items.Add((-2, PhoneOnly));
			}

			var from = skipsBefore ? this.current - 1 : 2;
			var to = skipsAfter ? this.current + 1 : this.PageCount - 1;

			for (var number = from; number <= to; number++) {
				items.Add((number, shortenedOnPhone && number != this.current ? WideOnly : null));
			}

			if (skipsAfter) {
				items.Add((-3, WideOnly));
			}

			if (shortenedOnPhone && this.current < this.PageCount - 1) {
				items.Add((-4, PhoneOnly));
			}

			if (this.PageCount > 1) {
				items.Add((this.PageCount, null));
			}

			return items;
		}
	}
}
