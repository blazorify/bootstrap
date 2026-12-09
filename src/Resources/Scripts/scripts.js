// Loaded both by a <script> tag and by components importing it, so a second run keeps the first instance.
window.Blazorify = window.Blazorify ?? (() => {
	class Blazorify {
		#clickListeners = {};
		#scrollLocks = 0;

		constructor() {
			this.#initialize();
		}

		#initialize() {
			document.addEventListener('click', async (event) => {
				await this.#handleClick(event);
			});
		}

		async #handleClick(event) {
			for (let listener of Object.values(this.#clickListeners)) {
				let element = event.target.closest(`[_bl_${listener.elementID}]`);

				// The toggle opens and closes its own menu; closing it here too would let the toggle reopen it.
				if (element && event.target.closest('[data-bs-toggle]')) {
					continue;
				}

				if (listener.mode === 'inside' || (listener.mode === 'outside' && !element)) {
					await listener.dotnetReference.invokeMethodAsync(listener.callbackName, event, listener.elementID);
				}
			}
		}

		onClickInside(dotnetReference, callbackName, elementID) {
			if (!elementID) {
				return;
			}

			let element = document.querySelector(`[_bl_${elementID}]`);

			if (!element) {
				return;
			}

			this.#clickListeners[elementID] = {
				dotnetReference: dotnetReference,
				callbackName: callbackName,
				elementID: elementID,
				element: element,
				mode: 'inside'
			};
		}

		offClickInside(elementID) {
			if (!elementID) {
				return;
			}

			let element = document.querySelector(`[_bl_${elementID}]`);

			if (!element) {
				return;
			}

			delete this.#clickListeners[elementID];
		}

		onClickOutside(dotnetReference, callbackName, elementID) {
			if (!elementID) {
				return;
			}

			let element = document.querySelector(`[_bl_${elementID}]`);

			if (!element) {
				return;
			}

			this.#clickListeners[elementID] = {
				dotnetReference: dotnetReference,
				callbackName: callbackName,
				elementID: elementID,
				element: element,
				mode: 'outside'
			};
		}

		offClickOutside(elementID) {
			if (!elementID) {
				return;
			}

			let element = document.querySelector(`[_bl_${elementID}]`);

			if (!element) {
				return;
			}

			delete this.#clickListeners[elementID];
		}

		lockScroll() {
			if (this.#scrollLocks++ === 0) {
				document.body.classList.add('modal-open');
				document.body.style.overflow = 'hidden';
			}
		}

		unlockScroll() {
			if (this.#scrollLocks > 0 && --this.#scrollLocks === 0) {
				document.body.classList.remove('modal-open');
				document.body.style.overflow = '';
			}
		}
	}

	return new Blazorify();
})();
