import type ScreenWriter from '../../../../screen/writer.js';
import Item from '../../../item/this.js';
import type Writer from '../../../item/wire/kind/plang/writer.js';
import type Type from '../../../this.js';

/** Html: shown as what it makes, its scripts run. */
export default class Html extends Item {
    static readonly kind = 'html';

    readonly #source: string;

    constructor(source: string, type: Type) {
        super(type);
        this.#source = source;
    }

    override async show(writer: ScreenWriter): Promise<void> { writer.html(this.#source); }

    async letters(): Promise<string> { return this.#source; }

    async output(writer: Writer): Promise<void> { writer.string(this.#source); }
}
