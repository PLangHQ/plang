import type Context from '../../../../actor/context/this.js';
import AppException from '../../../../error/exception.js';
import Error from '../../../../error/this.js';

/** The type a value's token alone says it is. */
export type Token = 'null' | 'text' | 'number' | 'bool' | 'dict' | 'list';

/**
 * Pulls json apart, one token at a time, for the types to read themselves from. Not `JSON.parse`: that rounds a large number,
 * reads what nobody asked for, and forgets the characters a signature covers.
 */
export default class Reader {
    // as deep as plang's own readers go
    static readonly #deepest = 64;

    readonly #text: string;
    #at = 0;
    #depth = 0;

    // just inside an object or an array, where no comma comes first
    #isFirst = false;

    constructor(text: string, readonly context: Context) { this.#text = text; }

    /** Another reader standing where this one does, to look ahead with. */
    fork(): Reader {
        const reader = new Reader(this.#text, this.context);
        reader.#at = this.#at;
        reader.#depth = this.#depth;
        return reader;
    }

    /** Why what stands here can't be read. */
    refusal(reason: string): AppException {
        return new AppException(new Error(`not plang's format, at character ${this.#at}: ${reason}`, 'PlangDeserializeError', 400));
    }

    /** What the value here is, by its first character. Nothing is read. */
    token(): Token {
        switch (this.#next()) {
            case '"': return 'text';
            case '{': return 'dict';
            case '[': return 'list';
            case 't': case 'f': return 'bool';
            case 'n': return 'null';
            default: return 'number';
        }
    }

    /** Whether the value here is null; one that is, is read. */
    null(): boolean { return this.#take('null'); }

    bool(): boolean {
        if (this.#take('true')) return true;
        if (this.#take('false')) return false;
        throw this.refusal('expected true or false');
    }

    string(): string {
        if (this.#next() !== '"') throw this.refusal('expected a string');
        let end = this.#at + 1;
        while (end < this.#text.length && this.#text[end] !== '"') end += this.#text[end] === '\\' ? 2 : 1;
        const written = this.#text.slice(this.#at, end + 1);
        try {
            const value = JSON.parse(written) as string;
            this.#at = end + 1;
            return value;
        } catch { throw this.refusal('a string that is no json string'); }
    }

    /** A number's digits, as they are written. */
    digits(): string {
        this.#next();
        const number = /-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?/y;
        number.lastIndex = this.#at;
        const digits = number.exec(this.#text)?.[0];
        if (digits === undefined) throw this.refusal('expected a number');
        this.#at += digits.length;
        return digits;
    }

    beginObject(): void { this.#begin('{', 'an object'); }

    /** The next name in the object, the reader left at its value; null when the object ends. */
    nextName(): string | null {
        if (!this.#more('}')) return null;
        const name = this.string();
        this.#expect(':', "':' after a name");
        return name;
    }

    beginArray(): void { this.#begin('[', 'an array'); }

    /** Whether the array has another element, the reader left at it. */
    nextElement(): boolean { return this.#more(']'); }

    /** Goes past the value here, whatever it is. What is no json is refused. */
    skip(): void {
        switch (this.token()) {
            case 'null': if (!this.null()) throw this.refusal('expected a value'); break;
            case 'bool': this.bool(); break;
            case 'text': this.string(); break;
            case 'number': this.digits(); break;
            case 'dict':
                this.beginObject();
                while (this.nextName() !== null) this.skip();
                break;
            case 'list':
                this.beginArray();
                while (this.nextElement()) this.skip();
                break;
        }
    }

    /** The value here as it was written, every character of it. */
    slice(): string {
        this.#next();
        const start = this.#at;
        this.skip();
        return this.#text.slice(start, this.#at);
    }

    /** Refuses anything after the value that was read. */
    end(): void {
        if (this.#next() !== undefined) throw this.refusal('something stands after the value');
    }

    #begin(bracket: string, what: string): void {
        this.#expect(bracket, what);
        if (++this.#depth > Reader.#deepest) throw this.refusal(`nested deeper than ${Reader.#deepest} levels`);
        this.#isFirst = true;
    }

    // whether something stands before the closing bracket, past the comma between; the bracket is read when nothing does
    #more(bracket: string): boolean {
        const isFirst = this.#isFirst;
        this.#isFirst = false;
        if (this.#next() === bracket) {
            this.#at++;
            this.#depth--;
            return false;
        }
        if (!isFirst) this.#expect(',', `',' or '${bracket}'`);
        return true;
    }

    #expect(character: string, what: string): void {
        if (this.#next() !== character) throw this.refusal(`expected ${what}`);
        this.#at++;
    }

    #take(word: string): boolean {
        this.#next();
        if (!this.#text.startsWith(word, this.#at)) return false;
        this.#at += word.length;
        return true;
    }

    // the character here, past the space before it; undefined at the end
    #next(): string | undefined {
        while (' \t\r\n'.includes(this.#text[this.#at] ?? '!')) this.#at++;
        return this.#text[this.#at];
    }
}
