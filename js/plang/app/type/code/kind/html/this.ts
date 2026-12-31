import type ScreenWriter from '../../../../screen/writer.js';
import Code from '../../this.js';

/** Html, a page's own: shown as what it makes, its scripts run. */
export default class Html extends Code {
    static readonly kind = 'html';

    override async show(writer: ScreenWriter): Promise<void> { writer.html(await this.letters()); }
}
