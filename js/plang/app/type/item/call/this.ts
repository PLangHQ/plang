import type Type from '../../this.js';
import Dict from '../dict/this.js';
import type Reader from '../kind/json/reader.js';
import type Item from '../this.js';
import ElementCall from './element/this.js';
import GoalCall from './goal/this.js';

/** The type `call`: its value says what to call, an element and its verb, or a goal; its Data's properties are what it is called
 *  with. */
export default class Call {
    static readonly type = 'call';

    static read(reader: Reader, type: Type): Item {
        const value = Dict.read(reader, type);
        const goal = value.get('goal'), element = value.get('element'), verb = value.get('verb');
        if (goal !== null) return new GoalCall(goal, value);
        if (element !== null && verb !== null) return new ElementCall(element, verb, value);
        throw reader.refusal('a call says a goal, or an element and its verb');
    }

    static create(): null { return null; }
}
