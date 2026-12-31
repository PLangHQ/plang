import type Context from '../../../actor/context/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type Dict from '../dict/this.js';
import Item from '../this.js';
import type Writer from '../wire/kind/plang/writer.js';

/** A call: its value says what to call; its Data's properties are what it is called with. */
export default abstract class Call extends Item {
    readonly #value: Dict;

    constructor(value: Dict) {
        super(value.type);
        this.#value = value;
    }

    letters(context: Context): Promise<string> { return this.#value.letters(context); }

    output(writer: Writer): Promise<void> { return this.#value.output(writer); }

    /** The word it says under `name`. One that says none, or none that can be read, is refused. */
    protected async word(name: string, context: Context): Promise<string> {
        const data = this.#value.get(name);
        const value = await data?.value();
        if (data?.error) throw new AppException(data.error);
        if (!value || value.type.isNull) throw new AppException(new Error(`a call says no ${name}`, 'CallInvalid', 400));
        return value.letters(context);
    }
}
