import type Context from '../../../../actor/context/this.js';
import type Message from '../../../../channel/type/message/this.js';
import type Data from '../../../../data/this.js';
import Dict from '../../dict/this.js';
import Item from '../../this.js';
import type Writer from '../../wire/kind/plang/writer.js';

/** A call of a goal, with each property as an input under its name. */
export default class GoalCall extends Item {
    readonly #goal: Data;
    readonly #value: Dict;

    /** `value`: the whole of what it says, `goal` in it. */
    constructor(goal: Data, value: Dict) {
        super(value.type);
        this.#goal = goal;
        this.#value = value;
    }

    override async land(data: Data, message: Message): Promise<void> {
        const app = message.app;
        const address = await (await this.#goal.value()).letters(data.context);
        await app.goal.get(address).call(new Dict(data.property.list, app.type.get(Dict.type)), message.asker);
    }

    letters(context: Context): Promise<string> { return this.#value.letters(context); }

    output(writer: Writer): Promise<void> { return this.#value.output(writer); }
}
