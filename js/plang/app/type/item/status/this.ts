import type Reader from '../kind/json/reader.js';
import type Writer from '../wire/kind/plang/writer.js';

/** An outcome's code, and its reason in words when whoever answered gave one. */
export default class Status {
    constructor(readonly code: number, readonly text: string | null = null) { }

    /** A status is written as its code and text, or as its code alone. */
    static read(reader: Reader): Status {
        if (reader.token() === 'number') return new Status(Number(reader.digits()));
        let code = 0;
        let text: string | null = null;
        reader.beginObject();
        for (let name = reader.nextName(); name !== null; name = reader.nextName()) {
            switch (name.toLowerCase()) {
                case 'code': code = Number(reader.digits()); break;
                case 'text': text = reader.string(); break;
                default: reader.skip(); break;
            }
        }
        return new Status(code, text);
    }

    async output(writer: Writer): Promise<void> {
        if (this.text === null) { writer.raw(String(this.code)); return; }
        writer.beginObject();
        writer.name('code'); writer.raw(String(this.code));
        writer.name('text'); writer.string(this.text);
        writer.endObject();
    }
}
