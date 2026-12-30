import type Context from '../../../../actor/context/this.js';
import AppException from '../../../../error/exception.js';
import Error from '../../../../error/this.js';

/** Writes json, for a value to write itself into. */
export default class JsonWriter {
    // as deep as plang's readers read
    static readonly #deepest = 64;

    #text = '';
    #depth: number;

    // a value stands before this place, so a comma comes first
    #isAfter = false;

    /** `context`: who asks for the write. `depth`: the levels what is written will stand under. */
    constructor(readonly context: Context, depth = 0) { this.#depth = depth; }

    /** What is written so far. */
    get text(): string { return this.#text; }

    null(): void { this.raw('null'); }
    bool(value: boolean): void { this.raw(value ? 'true' : 'false'); }
    string(value: string): void { this.raw(JSON.stringify(value)); }

    /** Characters that already are json, as they stand. */
    raw(json: string): void {
        this.#separate();
        this.#text += json;
        this.#isAfter = true;
    }

    beginObject(): void { this.#begin('{'); }
    name(name: string): void {
        this.#separate();
        this.#text += `${JSON.stringify(name)}:`;
    }
    endObject(): void { this.#end('}'); }

    beginArray(): void { this.#begin('['); }
    endArray(): void { this.#end(']'); }

    #begin(bracket: string): void {
        if (++this.#depth > JsonWriter.#deepest)
            throw new AppException(new Error(`a value nested deeper than ${JsonWriter.#deepest} levels can't be written`, 'ValueTooDeep', 400));
        this.#separate();
        this.#text += bracket;
    }

    #end(bracket: string): void {
        this.#depth--;
        this.#text += bracket;
        this.#isAfter = true;
    }

    #separate(): void {
        if (this.#isAfter) this.#text += ',';
        this.#isAfter = false;
    }
}
