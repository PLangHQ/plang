import type Context from '../actor/context/this.js';
import type Reader from '../type/item/kind/json/reader.js';
import Item from '../type/item/this.js';
import Status from '../type/item/status/this.js';
import type Writer from '../type/item/wire/kind/plang/writer.js';
import Type from '../type/this.js';
import AppException from './exception.js';

/** Why something failed. A Data that holds one is that failure. */
export default class Error extends Item {
    static readonly type = 'error';

    /** Read as soon as it arrives: a received failure is known at once. */
    static readonly eager = true;

    readonly status: Status;
    fixSuggestion: string | null = null;
    helpfulLinks: string | null = null;

    /** The errors that caused this one. */
    readonly list: Error[] = [];

    constructor(readonly message: string, readonly key = 'Error', status: Status | number = 400,
        readonly id: string = crypto.randomUUID(), readonly createdUtc = new Date().toISOString()) {
        super(new Type(Error.type, Error));
        this.status = typeof status === 'number' ? new Status(status) : status;
    }

    override get error(): Error { return this; }

    /** The error behind anything thrown: the one it carries, or one naming what JavaScript threw. */
    static from(thrown: unknown): Error {
        return thrown instanceof AppException ? thrown.error : new Error(String(thrown), 'ServiceError', 500);
    }

    static create(raw: unknown): Error | null { return raw instanceof Error ? raw : null; }

    static read(reader: Reader): Error {
        let id = '', message = '', key = 'Error', createdUtc = '';
        let status = new Status(400);
        let fixSuggestion: string | null = null, helpfulLinks: string | null = null;
        const list: Error[] = [];

        reader.beginObject();
        for (let name = reader.nextName(); name !== null; name = reader.nextName()) {
            switch (name.toLowerCase()) {
                case 'id': id = reader.string(); break;
                case 'message': message = reader.string(); break;
                case 'key': key = reader.string(); break;
                case 'status': status = Status.read(reader); break;
                case 'createdutc': createdUtc = reader.string(); break;
                case 'fixsuggestion': fixSuggestion = reader.string(); break;
                case 'helpfullinks': helpfulLinks = reader.string(); break;
                case 'list':
                    reader.beginArray();
                    while (reader.nextElement()) list.push(Error.read(reader));
                    break;
                default: reader.skip(); break;
            }
        }
        const error = new Error(message, key, status, id, createdUtc);
        error.fixSuggestion = fixSuggestion;
        error.helpfulLinks = helpfulLinks;
        error.list.push(...list);
        return error;
    }

    async letters(_context: Context): Promise<string> { return `[${this.key}] ${this.message}`; }

    async output(writer: Writer): Promise<void> {
        writer.beginObject();
        writer.name('id'); writer.string(this.id);
        writer.name('message'); writer.string(this.message);
        writer.name('key'); writer.string(this.key);
        writer.name('status'); await this.status.output(writer);
        writer.name('createdUtc'); writer.string(this.createdUtc);
        if (this.fixSuggestion !== null) { writer.name('fixSuggestion'); writer.string(this.fixSuggestion); }
        if (this.helpfulLinks !== null) { writer.name('helpfulLinks'); writer.string(this.helpfulLinks); }
        if (this.list.length > 0) {
            writer.name('list');
            writer.beginArray();
            for (const cause of this.list) await cause.output(writer);
            writer.endArray();
        }
        writer.endObject();
    }
}
