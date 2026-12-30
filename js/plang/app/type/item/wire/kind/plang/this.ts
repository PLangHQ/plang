import type Context from '../../../../../actor/context/this.js';
import Schema from '../../../../../data/schema/this.js';
import type Data from '../../../../../data/this.js';
import Error from '../../../../../error/this.js';
import Reader from '../../../kind/json/reader.js';
import Writer from './writer.js';

/** plang's own format: a whole Data as text. */
export default class Plang {
    readonly #schema = new Schema();

    /** The Data `text` says, born in `context`. Text that isn't the format is a Data holding why. */
    decode(text: string, context: Context): Data {
        try {
            const reader = new Reader(text, context);
            const data = this.#schema.read(reader);
            reader.end();
            return data;
        }
        catch (thrown) { return context.error(Error.from(thrown)); }
    }

    /** `data` as text, in the signature layer it holds, if any. */
    async encode(data: Data, context: Context): Promise<Data> {
        try {
            const writer = new Writer(context);
            if (data.signature) await data.signature.output(writer);
            else await data.output(writer, true);
            return context.ok(writer.text);
        }
        catch (thrown) { return context.error(Error.from(thrown)); }
    }
}
