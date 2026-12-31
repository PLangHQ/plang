import Answer from '../../../channel/answer/this.js';
import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import Goal from '../../../goal/this.js';
import type Element from '../../../screen/element/this.js';
import Dict from '../dict/this.js';
import List from '../list/this.js';
import Writer from '../wire/kind/plang/writer.js';

/** An event: its value says the element, the moment it is `on`, `when`, and as `action` what runs, each what the server could send on
 *  its own. It is bound on the elements that are on the page now, and goes with each, or with the page. When the page its answer is
 *  about is gone, it is bound on none. */
export default class Event extends Dict {
    static override readonly type = 'event';

    static override create(): null { return null; }

    override async land(data: Data, answer: Answer): Promise<Data> {
        const { app } = answer, { context } = data;
        const on = await this.word('on', context), when = await this.word('when', context);
        const action = await this.#action();
        const writer = new Writer(context);
        await action.output(writer);
        const selector = app.screen.element.get(await this.word('element', context));
        if (answer.isGone) return data;   // asked last: the page may turn while the words are read
        for (const element of selector.named)
            element.on.get(on).bind(when, () => this.#run(element, action.list), answer.first, writer.text);
        return data;
    }

    async #action(): Promise<List> {
        const list = await this.get('action')?.item();
        if (!(list instanceof List)) throw new AppException(new Error("an event's action is a list", 'ValueRequired', 400));
        return list;
    }

    // each when the one before it is done. One that fails is shown, and stops what comes after it: the rest, and the moment itself
    async #run(element: Element, action: readonly Data[]): Promise<boolean> {
        const answer = new Answer(new Goal(location.href, element.app), element);
        for (const data of action) if (!(await answer.arrived(data)).success) return false;
        return true;
    }
}
