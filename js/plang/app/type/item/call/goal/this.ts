import type Message from '../../../../channel/type/message/this.js';
import type Data from '../../../../data/this.js';
import Goal from '../../../../goal/this.js';
import Dict from '../../dict/this.js';
import Call from '../this.js';

/** A call of a goal, with each property as an input under its name; one with none is asked for. What it answers is part of the answer the call came in. */
export default class GoalCall extends Call {
    override async land(data: Data, message: Message): Promise<void> {
        const goal = new Goal(await this.word('goal', data.context), message.app);
        const input = data.hasProperty ? new Dict(data.property.list, message.app.type.get(Dict.type)) : undefined;
        await goal.start(message.asker, input, message);
    }
}
