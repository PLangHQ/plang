import type PlangError from './this.js';

/** An error on its way out of a place that can't answer a Data. It carries the error whole; whoever catches it answers that. */
export default class AppException extends Error {
    constructor(readonly error: PlangError) { super(error.message); }
}
