import type Data from '../../../data/this.js';
import type Error from '../../../error/this.js';
import On from '../this.js';

/** A moment about a Data: what is sent, and after it what came back. */
export default class DataOn extends On<Data> {
    protected override stopped(data: Data): Data { return data.context.ok(); }
    protected override failed(data: Data, error: Error): Data { return data.context.error(error); }
}
