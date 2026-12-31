import type Message from '../../../../channel/type/message/this.js';
import type Data from '../../../../data/this.js';
import Call from '../this.js';

/** A verb asked of an element: a write of the property `value`, a Data, there. */
export default class ElementCall extends Call {
    override async land(data: Data, message: Message): Promise<void> {
        const selector = await this.word('element', data.context);
        const verb = await this.word('verb', data.context);
        await message.app.screen.element.get(selector).land(message, verb, data.property.get('value') ?? data.context.ok());
    }
}
