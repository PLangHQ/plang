import type Answer from '../../../channel/answer/this.js';
import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import Goal from '../../../goal/this.js';
import type Type from '../../this.js';
import type Reader from '../kind/json/reader.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

/** A move of the page: to the address it holds, which asks for nothing, or with none, the property `step` through the browser's
 *  history. */
export default class Navigate extends Item {
    static readonly type = 'navigate';

    readonly #address: string | null;

    constructor(address: string | null, type: Type) {
        super(type);
        this.#address = address;
    }

    static read(reader: Reader, type: Type): Navigate { return new Navigate(reader.string(), type); }

    static empty(type: Type): Navigate { return new Navigate(null, type); }

    static create(): null { return null; }

    override async land(data: Data, answer: Answer): Promise<Data> {
        if (this.#address === null) answer.step(await this.#step(data));
        else answer.move(new Goal(this.#address, answer.app), (await data.property.get('replace')?.item())?.isTruthy ?? false);
        return data;
    }

    async #step(data: Data): Promise<number> {
        const step = await (await data.property.get('step')?.item())?.letters(data.context);
        if (step === undefined || !/^-?\d+$/.test(step))
            throw new AppException(new Error('a navigate says an address, or a whole number as its step', 'ValueRequired', 400));
        return Number(step);
    }

    async letters(): Promise<string> { return this.#address ?? ''; }

    async output(writer: Writer): Promise<void> {
        if (this.#address === null) writer.null();
        else writer.string(this.#address);
    }
}
