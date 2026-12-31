import type Type from '../../../this.js';
import Dict from '../../dict/this.js';
import type Reader from '../../kind/json/reader.js';
import ElementCall from '../element/this.js';
import GoalCall from '../goal/this.js';
import type Call from '../this.js';

/** Reads the type `call`: one that says a goal calls it, one that says an element and a verb asks that of the element. */
export default class CallReader {
    static readonly type = 'call';

    static read(reader: Reader, type: Type): Call {
        const value = Dict.read(reader, type);
        if (value.get('goal') !== null) return new GoalCall(value);
        if (value.get('element') !== null && value.get('verb') !== null) return new ElementCall(value);
        throw reader.refusal('a call says a goal, or an element and its verb');
    }

    static create(): null { return null; }
}
