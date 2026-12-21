using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Blazorify.Bootstrap.Attributes;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// Bootstrap's pagination: it draws the pages itself from <see cref="PageCount"/>, or holds the
	/// <see cref="BuiPaginationItem"/> entries written inside it.
	/// </summary>
	public partial class BuiPagination : BuiContentComponentBase {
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
		/// How many pages there are. Above 7, the pages far from the current one are shortened to an ellipsis.
		/// Leave it out to write the items yourself.
		/// </summary>
		[Parameter]
		public Int32 PageCount { get; set; } = 0;

		/// <summary>
		/// <see cref="Bootstrap.Size.Small"/> or <see cref="Bootstrap.Size.Large"/>.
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

		// Each ellipsis is a negative number: minus the page before it, so no two are alike.
		private List<Int32> GetNumbers() {
			if (this.PageCount <= 7) {
				return [.. Enumerable.Range(1, this.PageCount)];
			}

			var numbers = new List<Int32>();
			var previous = 0;

			foreach (var number in new[] { 1, this.current - 1, this.current, this.current + 1, this.PageCount }) {
				if (number <= previous || number > this.PageCount) {
					continue;
				}

				// An ellipsis that hides a single page takes the room the page itself would.
				if (number - previous == 2) {
					numbers.Add(number - 1);
				} else if (number - previous > 2) {
					numbers.Add(-previous);
				}

				numbers.Add(number);
				previous = number;
			}

			return numbers;
		}
	}
}
