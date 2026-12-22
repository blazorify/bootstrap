// Loaded both by a <script> tag and by components importing it, so a second run keeps the first instance.
window.Blazorify = window.Blazorify ?? (() => {
	class Blazorify {
		#clickListeners = {};
		#scrollLocks = 0;
		#slides = new WeakMap();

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

		// Resolves to true when a later slide of the same element took over, so its caller leaves the element alone.
		async slide(element, open) {
			if (!element) {
				return false;
			}

			let slide = {};
			let sideways = element.classList.contains('collapse-horizontal');
			let property = sideways ? 'width' : 'height';
			let size = element.getBoundingClientRect()[property];

			this.#slides.set(element, slide);

			element.classList.remove('collapse', 'show');
			element.classList.add('collapsing');
			element.style[property] = `${size}px`;

			// Reading the size makes the browser take the starting point in before the end point is set.
			let full = sideways ? element.scrollWidth : element.scrollHeight;

			element.style[property] = open ? `${full}px` : '0px';

			// Without a transition, as under reduced motion, there is nothing to wait for.
			let transitions = element.getAnimations().filter((animation) => animation.transitionProperty === property);

			await Promise.allSettled(transitions.map((transition) => transition.finished));

			if (this.#slides.get(element) !== slide) {
				return true;
			}

			this.#slides.delete(element);

			element.classList.remove('collapsing');
			element.classList.add('collapse');
			element.classList.toggle('show', open);
			element.style[property] = '';

			return false;
		}
	}

	return new Blazorify();
})();
