import type Context from '../../../actor/context/this.js';
import type Data from '../../../data/this.js';
import AppException from '../../../error/exception.js';
import Error from '../../../error/this.js';
import type Goal from '../../../goal/this.js';
import type Element from '../../../screen/element/this.js';
import type App from '../../../this.js';

/** One request and its answer. What is sent is signed for this request alone; the answer is one Data a line, each landing as it
 *  arrives. */
export default class Message {
    /** The most bytes one line of an answer has. */
    static readonly #cap = 16 * 1024 * 1024;
    static readonly #format = 'application/plang';
    static readonly #newline = 10;

    /** The one the person asked: this, or for a call that came in an answer, the one that answer is to. All they answer is one
     *  answer. */
    readonly first: Message;

    /** When it was asked, on the page's own clock. */
    readonly started = performance.now();

    /** Whether the page already was at the goal's address when it was asked: back and forward move it first. */
    readonly #wasCurrent: boolean;
    readonly #data: Data | null;
    #isLanded = false;

    /** `data`: what is sent in the body; null when there is none. `outer`: the one in whose answer this was asked for. */
    constructor(readonly goal: Goal, data: Data | null, readonly asker: Element, outer: Message | null = null) {
        this.first = outer?.first ?? this;
        this.#data = data;
        this.#wasCurrent = goal.isCurrent;
    }

    get app(): App { return this.asker.app; }

    /** Whether the page has left the address this was asked for. */
    get isLeft(): boolean { return this.#wasCurrent && !this.goal.isCurrent; }

    /** Sends it and lands what comes back; answers the last of that. */
    async start(): Promise<Data> {
        let answer: Data | null = null;
        try {
            const response = await this.#send();
            if (response.body !== null)
                for await (const line of this.#lines(response.body))
                    if (line.trim() !== '') answer = await this.#arrived(this.app.type.plang.decode(line, this.#context));
            if (answer === null && !response.ok)
                throw new AppException(new Error(`${this.goal.path} answered ${response.status} and nothing more`, 'NoAnswer', response.status));
        }
        catch (thrown) { answer = await this.#arrived(this.#context.error(Error.from(thrown))); }
        return answer ?? this.#context.ok();
    }

    /** Lands `data` where the asker's answers go: the first in place of what is there, the ones after it behind it. */
    async land(data: Data): Promise<void> {
        await this.asker.target.land(this, this.first.#isLanded ? 'append' : 'replace', data);
        this.first.#isLanded = true;
    }

    /** `error` is part of the answer: it is shown with the asker. */
    fail(error: Error): Promise<void> { return this.asker.fail(error, this.first); }

    // what arrives is the server's
    get #context(): Context { return this.app.actor.service.context; }

    // one that can't land is a failure of its own, and lands as that
    async #arrived(data: Data): Promise<Data> {
        try {
            await data.land(this);
            return data;
        }
        catch (thrown) {
            const error = Error.from(thrown);
            await this.fail(error);
            return this.#context.error(error);
        }
        finally { this.app.screen.error.stand(this.first); }   // a script or an event of the line may have taken one away
    }

    async #send(): Promise<Response> {
        const user = this.app.actor.user;
        const method = this.#data === null ? 'GET' : 'POST';
        const url = new URL(this.goal.url);
        url.hash = '';   // a section is the browser's own, and never sent
        // what an address elsewhere says would run as this site's own, beside the user's key. The browser refuses a redirect there
        // (mode), but takes a `data:` address, and a `blob:` has this site's origin
        if (url.protocol !== location.protocol || url.origin !== location.origin)
            throw new AppException(new Error(`${url.protocol}//${url.host} is not this site: only its own goals are called`, 'NotThisSite', 403));
        const text = await this.#signed(this.#data ?? user.context.ok(), `plang request ${method} ${url.href}`);
        // never the browser's own cache: back to this address from another site would show the Data in place of the page
        const request: RequestInit = { method, cache: 'no-store', mode: 'same-origin' };
        const response = await this.#connected(() => fetch(url, this.#data === null
            ? { ...request, headers: { Accept: Message.#format, 'X-Signature': text } }
            : { ...request, headers: { Accept: Message.#format, 'Content-Type': Message.#format }, body: text }));
        if (!response.headers.get('Content-Type')?.startsWith(Message.#format))
            throw new AppException(new Error(`${url.pathname} answered ${response.status} and nothing in plang's format`, 'NotPlang', 502,
                { fixSuggestion: 'a link to what is no page of plang, a file say, takes rel="external"' }));
        return response;
    }

    // a copy is signed: whoever gave the Data keeps it as it was
    async #signed(data: Data, contract: string): Promise<string> {
        const user = this.app.actor.user;
        const signed = await user.identity.sign(data.copy(), [contract]);
        const text = signed.success ? await this.app.type.plang.encode(signed, user.context) : signed;
        if (text.error) throw new AppException(text.error);
        return (await text.value()).letters(user.context);
    }

    async #connected<T>(ask: () => Promise<T>): Promise<T> {
        try { return await ask(); }
        catch (thrown) {
            throw new AppException(new Error(`the connection to ${this.goal.url.host} failed: ${String(thrown)}`, 'ConnectionFailed', 503));
        }
    }

    // the answer's lines, each as soon as it is whole
    async *#lines(body: ReadableStream<Uint8Array<ArrayBuffer>>): AsyncGenerator<string> {
        const reader = body.getReader();
        let part: Uint8Array<ArrayBuffer>[] = [], size = 0;
        const add = (bytes: Uint8Array<ArrayBuffer>): void => {
            part.push(bytes);
            size += bytes.length;
            if (size > Message.#cap)
                throw new AppException(new Error(`a line of the answer is larger than ${Message.#cap} bytes`, 'AnswerTooLarge', 413));
        };
        const line = (): Promise<string> => {
            const whole = new Blob(part);
            part = [];
            size = 0;
            return whole.text();
        };
        try {
            for (;;) {
                const { value } = await this.#connected(() => reader.read());
                if (value === undefined) break;
                let start = 0;
                for (let end = value.indexOf(Message.#newline); end >= 0; end = value.indexOf(Message.#newline, start)) {
                    add(value.subarray(start, end));
                    yield await line();
                    start = end + 1;
                }
                add(value.subarray(start));
            }
            yield await line();
        }
        finally { await reader.cancel().catch(() => undefined); }   // one that was stopped sends no more
    }
}
