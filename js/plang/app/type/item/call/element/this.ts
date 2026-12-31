import type Context from '../../../../actor/context/this.js';
import type Message from '../../../../channel/type/message/this.js';
import type Data from '../../../../data/this.js';
import type Dict from '../../dict/this.js';
import Item from '../../this.js';
import type Writer from '../../wire/kind/plang/writer.js';

/** A verb asked of an element: a write of the property `value`, a Data, there. */
export default class ElementCall extends Item {
    readonly #element: Data;
    readonly #verb: Data;
    readonly #value: Dict;

    /** `value`: the whole of what it says, `element` and `verb` in it. */
    constructor(element: Data, verb: Data, value: Dict) {
        super(value.type);
        this.#element = element;
        this.#verb = verb;
        this.#value = value;
    }

    override async land(data: Data, message: Message): Promise<void> {
        const context = data.context;
        const selector = await (await this.#element.value()).letters(context);
        const verb = await (await this.#verb.value()).letters(context);
        await message.app.screen.element.get(selector).write(verb, data.property.get('value') ?? context.ok());
    }

    letters(context: Context): Promise<string> { return this.#value.letters(context); }

    output(writer: Writer): Promise<void> { return this.#value.output(writer); }
}
