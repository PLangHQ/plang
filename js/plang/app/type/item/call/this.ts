import type Answer from '../../../channel/answer/this.js';
import type Data from '../../../data/this.js';
import Goal from '../../../goal/this.js';
import Dict from '../dict/this.js';

/** A call of a goal: its value says which, its Data's properties are the inputs, each under its name. One with none is asked for.
 *  What the goal answers is part of the answer the call came in. */
export default class Call extends Dict {
    static override readonly type = 'call';

    static override create(): null { return null; }

    override async land(data: Data, answer: Answer): Promise<Data> {
        const goal = new Goal(await this.word('goal', data.context), answer.app);
        const input = data.hasProperty ? new Dict(data.property.list, answer.app.type.get(Dict.type)) : undefined;
        return goal.start(answer.asker, input, answer);
    }
}
