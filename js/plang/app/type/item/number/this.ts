import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type Type from '../../this.js';
import type Reader from '../kind/json/reader.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

const LongMin = -(2n ** 63n), LongMax = 2n ** 63n - 1n;

/** A number, held as its digits, so none is lost whatever its size. (`Num`: TypeScript keeps the word `Number`.) */
export default class Num extends Item {
    static readonly type = 'number';

    readonly #digits: string;

    // one JavaScript can't hold exactly is written as text, so no reader rounds it
    readonly #isText: boolean;

    constructor(digits: string, isText: boolean, type: Type) {
        super(type);
        this.#digits = digits;
        this.#isText = isText;
    }

    /** A number is written as a number or, when it is a large one, as text. One whose type names no kind takes its digits'. */
    static read(reader: Reader, type: Type): Num {
        const isText = reader.token() === 'text';
        const digits = isText ? reader.string() : reader.digits();
        if (isText && !/^-?\d+(\.\d+)?([eE][+-]?\d+)?$/.test(digits)) throw reader.refusal('the text is no number');
        return new Num(digits, isText, type.kind === null ? type.kinded(Num.#kind(digits)) : type);
    }

    static create(raw: unknown, type: Type): Num | null {
        if (typeof raw === 'bigint')
            return new Num(String(raw), !Number.isSafeInteger(Number(raw)), type.kinded(Num.#kind(String(raw))));
        if (typeof raw !== 'number') return null;
        if (!Number.isFinite(raw)) throw new AppException(new Error(`${raw} is no number plang holds`, 'NumberNotFinite', 400));
        // an integer past what JavaScript counts exactly is a double's nearest, not a whole number somebody gave
        return new Num(String(raw), false, type.kinded(Number.isSafeInteger(raw) ? 'long' : 'double'));
    }

    // the kind digits are of when nothing names it: a whole number a long, or past one a biginteger; any other a double
    static #kind(digits: string): string {
        if (!/^-?\d+$/.test(digits)) return 'double';
        const whole = BigInt(digits);
        return whole >= LongMin && whole <= LongMax ? 'long' : 'biginteger';
    }

    /** Whether it is another number than 0: a digit of it is, before any exponent. */
    override get isTruthy(): boolean { return /^[^eE]*[1-9]/.test(this.#digits); }

    async letters(): Promise<string> { return this.#digits; }

    async output(writer: Writer): Promise<void> {
        if (this.#isText) writer.string(this.#digits);
        else writer.raw(this.#digits);
    }
}
