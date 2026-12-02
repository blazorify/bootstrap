// Formats an input while the visitor types. The server cannot: a round trip per key loses the caret.
// Each mask reads an entry (what was typed, without what the mask supplies) and writes the text for it.
// IMask in C# holds the same rules; where the two disagree, the server overwrites what is being typed.

const isDigit = (character) => /^[0-9]$/.test(character);
const isLetter = (character) => /^\p{L}$/u.test(character);

// Code units, not code points: that is how C# and selectionStart count.
const characters = (text) => text.split('');

const readSlots = (text, slots) => {
	let entry = '';
	let position = 0;

	for (const character of characters(text)) {
		let next = position;

		while (next < slots.length && slots[next].literal !== null && slots[next].literal !== character) {
			next++;
		}

		if (next >= slots.length) {
			continue;
		}

		if (slots[next].literal !== null) {
			position = next + 1;
		} else if (fits(character, slots[next])) {
			entry += character;
			position = next + 1;
		}
	}

	return entry;
};

const fits = (character, slot) => {
	switch (slot.accepts) {
		case 'digit':
			return isDigit(character);
		case 'letter':
			return isLetter(character);
		default:
			return isDigit(character) || isLetter(character);
	}
};

class PatternMask {
	constructor(options) {
		this.slots = options.slots;
		this.open = options.slots.filter(slot => slot.literal === null);
	}

	read(text) {
		return readSlots(text, this.slots);
	}

	write(entry) {
		let text = '';
		let index = 0;

		for (const slot of this.slots) {
			if (index >= entry.length) {
				break;
			}

			text += slot.literal ?? entry[index++];
		}

		return text;
	}

	// Which characters of a written text were entered, rather than supplied.
	entered(text) {
		return characters(text).map((_, index) => this.slots[index].literal === null);
	}

	insert(before, inserted, after) {
		// A paste may carry the mask's own characters, digits included; a single key is always an entry.
		const pasted = inserted.length > 1 ? readSlots(inserted, this.#slotsAfter(before.length)) : inserted;
		let added = '';

		for (const character of characters(pasted)) {
			const slot = this.open[before.length + added.length];

			if (slot && fits(character, slot)) {
				added += character;
			}
		}

		// Never push out what is already there to make room for what is coming in.
		let best = null;

		for (let length = added.length; length >= 0; length--) {
			const kept = this.#keep(after, before.length + length);

			if (best === null || kept.length > best.kept.length) {
				best = { length, kept };
			}
		}

		return { entry: before + added.slice(0, best.length) + best.kept, caret: before.length + best.length };
	}

	remove(before, after) {
		return { entry: before + this.#keep(after, before.length), caret: before.length };
	}

	#keep(text, offset) {
		let kept = '';

		for (const character of characters(text)) {
			const slot = this.open[offset + kept.length];

			if (slot && fits(character, slot)) {
				kept += character;
			}
		}

		return kept;
	}

	#slotsAfter(count) {
		if (count === 0) {
			return this.slots;
		}

		return this.slots.slice(this.slots.indexOf(this.open[count - 1]) + 1);
	}

	rejoin(entry, left, right) {
		return [left, right];
	}

	isZero() {
		return false;
	}
}

class NumberMask {
	constructor(options) {
		Object.assign(this, options);
	}

	// What a previous text already held is kept, even where the mask would not let it be typed.
	read(text, previous = '') {
		const held = previous === '' ? '' : this.#read(previous, Infinity);
		const dot = held.indexOf('.');

		return this.#read(text, Math.max(this.decimals, dot < 0 ? 0 : held.length - dot - 1));
	}

	#read(text, decimals) {
		let body = text;

		for (const sign of [this.prefix.trim(), this.suffix.trim()]) {
			if (sign) {
				body = body.replace(sign, () => '');
			}
		}

		const first = body.search(/[0-9]/);
		const minus = body.search(/[-−]/);
		const point = this.#findPoint(body);
		let entry = minus >= 0 && (first < 0 || minus < first) ? '-' : '';

		for (let index = 0; index < body.length; index++) {
			if (index === point && decimals === 0) {
				break;
			}

			if (index === point) {
				entry += '.';
			} else if (isDigit(body[index])) {
				entry += body[index];
			}
		}

		const dot = entry.indexOf('.');

		return dot >= 0 ? entry.slice(0, dot + 1 + decimals) : entry;
	}

	write(entry) {
		if (entry === '') {
			return '';
		}

		const negative = entry[0] === '-';
		const [digits, fraction] = (negative ? entry.slice(1) : entry).split('.');
		let whole = '';
		let size = 0;
		let run = 0;

		for (let index = digits.length - 1; index >= 0; index--) {
			const limit = this.groupSizes.length === 0 ? 0 : this.groupSizes[Math.min(size, this.groupSizes.length - 1)];

			if (limit > 0 && run === limit) {
				whole = this.group + whole;
				size++;
				run = 0;
			}

			whole = digits[index] + whole;
			run++;
		}

		return (negative ? '-' : '') + this.prefix + whole + (fraction === undefined ? '' : this.point + fraction) + this.suffix;
	}

	entered(text) {
		const start = (text[0] === '-' ? 1 : 0) + this.prefix.length;
		const end = text.length - this.suffix.length;

		return characters(text).map((character, index) => {
			if (index === 0 && character === '-') {
				return true;
			}

			return index >= start && index < end && (isDigit(character) || character === this.point);
		});
	}

	insert(before, inserted, after) {
		const keys = inserted.length > 1 ? characters(this.read(inserted)) : [this.#key(inserted)];
		let left = before;
		let right = after;

		for (const key of keys) {
			if (key === '-') {
				if (left === '' && !right.startsWith('-')) {
					left = '-';
				}
			} else if (key === '.') {
				if (right.startsWith('.')) {
					left += '.';
					right = right.slice(1);
				} else if (this.decimals > 0 && !(left + right).includes('.') && right.length <= this.decimals) {
					left += left === '' || left === '-' ? '0.' : '.';
				}
			} else if (key !== null) {
				if (left === '' && right.startsWith('-')) {
					left = '-';
					right = right.slice(1);
				}

				const point = left.indexOf('.');

				if (point < 0 || left.length - point - 1 + right.length < this.decimals) {
					left = left.replace(/^(-?)0+$/, '$1') + key;
				}
			}
		}

		return { entry: left + right, caret: left.length };
	}

	remove(before, after) {
		return { entry: before + after, caret: before.length };
	}

	// Without its point 1.50 would become 150.
	rejoin(entry, left, right, forward) {
		if (!entry.includes('.') || (left + right).includes('.') || right === '') {
			return [left, right];
		}

		return forward ? [`${left}.`, right] : [left, `.${right}`];
	}

	isZero(text) {
		return /^-?[0.]+$/.test(this.read(text));
	}

	// A keypad has one decimal key, whatever the culture writes.
	#key(character) {
		if (isDigit(character)) {
			return character;
		}

		if (character === '-' || character === '−') {
			return '-';
		}

		if (character === this.point || ((character === '.' || character === ',') && character !== this.group)) {
			return '.';
		}

		return null;
	}

	#findPoint(body) {
		const separators = characters(body).flatMap((character, index) => ['.', ',', this.point].includes(character) ? [index] : []);

		if (separators.length === 0) {
			return -1;
		}

		const last = separators.at(-1);
		const count = separators.filter(index => body[index] === body[last]).length;

		if (count > 1) {
			return -1;
		}

		if (separators.length > 1 || body[last] === this.point) {
			return last;
		}

		const following = characters(body.slice(last)).filter(isDigit).length;

		return following === (this.groupSizes[0] ?? 3) ? -1 : last;
	}
}

export const createMask = (options) => {
	return options.kind === 'number' ? new NumberMask(options) : new PatternMask(options);
};

// Works out what an edit did from the text before it, the text after it and the caret it left.
export const edit = (mask, previous, current, caret, inputType) => {
	const known = mask.write(mask.read(previous, previous)) === previous ? previous : '';
	const end = Math.max(0, known.length - (current.length - caret));
	let start = 0;

	while (start < Math.min(end, caret) && known[start] === current[start]) {
		start++;
	}

	const entry = mask.read(known, known);
	const entered = mask.entered(known);
	const countTo = (index) => entered.slice(0, index).filter(Boolean).length;
	const inserted = known === '' ? current : current.slice(start, caret);
	let left = entry.slice(0, countTo(start));
	let right = known === '' ? '' : entry.slice(countTo(end));
	let result = null;

	if (inserted !== '') {
		[left, right] = mask.rejoin(entry, left, right, false);
		result = mask.insert(left, inserted, right);
	} else {
		// Only the mask's own characters went, so take the entered one the visitor was aiming at.
		if (left.length + right.length === entry.length && inputType?.startsWith('delete')) {
			if (inputType.endsWith('Forward')) {
				right = right.slice(1);
			} else if (inputType.endsWith('Backward')) {
				left = left.slice(0, -1);
			}
		}

		[left, right] = mask.rejoin(entry, left, right, inputType?.endsWith('Forward'));
		result = mask.remove(left, right);
	}

	const text = mask.write(result.entry);
	const positions = mask.entered(text).flatMap((isEntered, index) => isEntered ? [index] : []);
	const position = result.caret > 0 ? positions[result.caret - 1] + 1 : positions[0] ?? text.length;

	return { text, caret: position };
};

export const attach = (element, options) => {
	let mask = createMask(JSON.parse(options));
	let previous = element.value;
	let focused = false;
	let composing = false;
	const controller = new AbortController();
	const listen = (name, listener) => element.addEventListener(name, listener, { signal: controller.signal });

	const apply = (inputType) => {
		const result = edit(mask, previous, element.value, element.selectionStart ?? element.value.length, inputType);

		if (element.value !== result.text) {
			element.value = result.text;
		}

		if (document.activeElement === element) {
			element.setSelectionRange(result.caret, result.caret);
		}

		previous = result.text;
	};

	listen('beforeinput', (event) => {
		if (!composing) {
			previous = element.value;
		}
	});

	// Runs on the element, so before Blazor's listener on the document reads the value.
	listen('input', (event) => {
		// Letters still being composed, such as an accent waiting for its vowel, are not input yet.
		if (event.isComposing && /[^\x00-\x7f]/.test(event.data ?? '')) {
			composing = true;
			event.stopPropagation();
			return;
		}

		composing = false;
		apply(event.inputType);
	});

	listen('compositionend', () => {
		if (composing) {
			composing = false;
			element.dispatchEvent(new InputEvent('input', { bubbles: true }));
		}
	});

	listen('focus', () => {
		focused = true;
	});

	// A zero has no room left to type into, so the first click offers to replace it.
	listen('click', () => {
		if (focused && mask.isZero(element.value)) {
			element.select();
		}

		focused = false;
	});

	return {
		update: (newOptions) => {
			mask = createMask(JSON.parse(newOptions));
			previous = element.value;
		},
		dispose: () => controller.abort(),
	};
};
