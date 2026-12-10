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

// Every country's phone formats, from Google's libphonenumber; fetched once, by the first phone field.
let phones = null;

const loadPhones = () => {
	phones ??= fetch(new URL('./phone-metadata.json', import.meta.url)).then(response => response.json()).then(data => data.territories);
	return phones;
};

const startsWith = (text, pattern) => new RegExp(`^(?:${pattern})`).exec(text);
const matchesAll = (text, pattern) => new RegExp(`^(?:${pattern})$`).test(text);

// No calling code begins another, so the first one found is the only one.
const findByCode = (territories, digits) => {
	for (let length = 1; length <= Math.min(3, digits.length); length++) {
		const code = digits.slice(0, length);
		const sharing = territories.filter(territory => territory.code === code);

		if (sharing.length > 0) {
			const number = digits.slice(length);
			const territory = sharing.find(territory => territory.leading && startsWith(number, territory.leading))
				?? sharing.find(territory => territory.detect && matchesAll(number, territory.detect))
				?? sharing.find(territory => territory.main)
				?? sharing[0];

			return { territory, number };
		}
	}

	return null;
};

const writePhone = (territories, territory, number, international, codeEntered) => {
	let text = '';
	const entered = [];

	if (international) {
		text = `+${territory.code} `;
		entered.push(codeEntered, ...characters(territory.code).map(() => codeEntered), false);
	}

	const formats = (territory.formats ?? territories.find(other => other.code === territory.code && other.main)?.formats ?? [])
		.filter(format => !international || format.intl !== 'NA')
		.filter(format => !format.leading || startsWith(number, format.leading));

	let chosen = formats.find(format => matchesAll(number, format.pattern));
	let slots = chosen ? new RegExp(`^(?:${chosen.pattern})$`).exec(number) : null;

	// A number still being typed takes the first format long enough to hold it, filled as far as it goes.
	if (!chosen) {
		for (const format of formats) {
			const template = startsWith('999999999999999', format.pattern.replace(/\[[^\]]*\]/g, '\\d'));

			if (template && template[0].length >= number.length) {
				chosen = format;
				slots = template;
				break;
			}
		}
	}

	if (!chosen || number === '') {
		return { text: text + number, entered: [...entered, ...characters(number).map(() => true)] };
	}

	let pattern = international ? chosen.intl ?? chosen.format : chosen.format;

	if (!international && chosen.rule) {
		pattern = pattern.replace('$1', chosen.rule.replace('$FG', '$1'));
	}

	let used = 0;
	let last = text.length;

	for (let index = 0; index < pattern.length && used < number.length; index++) {
		if (pattern[index] === '$' && isDigit(pattern[index + 1] ?? '')) {
			const take = Math.min((slots[Number(pattern[index + 1])] ?? '').length, number.length - used);

			text += number.slice(used, used + take);
			entered.push(...Array(take).fill(true));
			used += take;
			last = text.length;
			index++;
		} else {
			text += pattern[index];
			entered.push(false);
		}
	}

	// The format's characters after the last digit typed wait for the next one.
	return { text: text.slice(0, last), entered: entered.slice(0, last) };
};

// With a country, the entry is the national number, and the national prefix or "+" and calling code are the
// mask's. A number typed with "+" is the visitor's own, written the way its calling code's country writes it.
class PhoneMask {
	static maxDigits = 17;

	constructor(options, territories) {
		this.territories = territories;
		this.territory = territories.find(territory => territory.id === options.country) ?? null;
		this.international = options.international;
	}

	read(text) {
		const digits = characters(text).filter(isDigit).slice(0, PhoneMask.maxDigits).join('');

		if (text.trimStart().startsWith('+')) {
			// Only the field's own "+373 " is the mask's; any other code was typed.
			return this.territory && this.international && digits.startsWith(this.territory.code)
				? digits.slice(this.territory.code.length)
				: `+${digits}`;
		}

		const prefix = this.territory?.prefixForParsing ?? this.territory?.prefix;
		const found = prefix ? startsWith(digits, prefix) : null;

		return found && found[0].length > 0 ? digits.slice(found[0].length) : digits;
	}

	render(entry) {
		if (entry === '') {
			return { text: '', entered: [] };
		}

		if (entry[0] === '+') {
			const found = findByCode(this.territories, entry.slice(1));

			return found && found.number !== ''
				? writePhone(this.territories, found.territory, found.number, true, true)
				: { text: entry, entered: characters(entry).map(() => true) };
		}

		return this.territory
			? writePhone(this.territories, this.territory, entry, this.international, false)
			: { text: entry, entered: characters(entry).map(() => true) };
	}

	write(entry) {
		return this.render(entry).text;
	}

	entered(text) {
		return this.render(this.read(text)).entered;
	}

	insert(before, inserted, after) {
		const keys = inserted.length > 1 ? characters(this.read(inserted)) : [inserted];
		let left = before;

		for (const key of keys) {
			const count = characters(left + after).filter(isDigit).length;

			if (key === '+') {
				if (left === '' && !after.startsWith('+')) {
					left = '+';
				}
			} else if (isDigit(key) && count < PhoneMask.maxDigits) {
				left += key;
			}
		}

		// The national prefix typed into an empty field is the mask's, as the server reads it. Kept as an entered
		// digit, the field showed "0" while the server sent back "", and fast typing landed on the wrong text.
		if (before === '' && after === '' && !left.startsWith('+')) {
			left = this.read(left);
		}

		return { entry: left + after, caret: left.length };
	}

	remove(before, after) {
		return { entry: before + after, caret: before.length };
	}

	rejoin(entry, left, right) {
		return [left, right];
	}

	isZero() {
		return false;
	}
}

export const createMask = async (options) => {
	if (options.kind === 'phone') {
		return new PhoneMask(options, await loadPhones());
	}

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
	// Typed in front of every entered character, what was typed is read from the start: a "+" typed over the
	// field's own "+373 " would otherwise match the mask's "+" and be lost.
	const inserted = known === '' ? current
		: countTo(start) === 0 ? current.slice(0, caret)
		: current.slice(start, caret);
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

export const attach = async (element, options) => {
	let mask = await createMask(JSON.parse(options));
	let previous = element.value;
	let focused = false;
	let composing = false;
	let valueAtFocus = element.value;
	let changeFired = false;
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
		valueAtFocus = element.value;
		changeFired = false;
	});

	listen('change', () => {
		changeFired = true;
	});

	// WebKit takes the value a script last wrote as the one the visitor left, so a field whose last key was
	// rewritten ("5" shown as "$5") never fires change. The server completes the number on change.
	listen('blur', () => {
		if (!changeFired && element.value !== valueAtFocus) {
			element.dispatchEvent(new Event('change', { bubbles: true }));
		}
	});

	// A zero has no room left to type into, so the first click offers to replace it.
	listen('click', () => {
		if (focused && mask.isZero(element.value)) {
			element.select();
		}

		focused = false;
	});

	return {
		update: async (newOptions) => {
			mask = await createMask(JSON.parse(newOptions));
			previous = element.value;
		},
		dispose: () => controller.abort(),
	};
};
