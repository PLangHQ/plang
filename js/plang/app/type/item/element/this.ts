import type Answer from '../../../channel/answer/this.js';
import type Data from '../../../data/this.js';
import Dict from '../dict/this.js';

/** Something asked of an element: its value says which element and the verb, its Data's property `value` what the verb is given. */
export default class Element extends Dict {
    static override readonly type = 'element';

    static override create(): null { return null; }

    override async land(data: Data, answer: Answer): Promise<Data> {
        const selector = await this.word('element', data.context);
        const verb = this.get('verb') === null ? 'replace' : await this.word('verb', data.context);
        await answer.app.screen.element.get(selector).land(answer, verb, data.property.get('value') ?? data.context.ok());
        return data;
    }
}
