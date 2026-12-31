import type Error from '../../../error/this.js';
import On from '../this.js';

/** A moment about an error: it is handed the error, before and after. */
export default class ErrorOn extends On<Error> {
    protected override stopped(error: Error): Error { return error; }
    protected override failed(error: Error): Error { return error; }
}
