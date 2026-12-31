import type Context from '../../actor/context/this.js';
import type Data from '../../data/this.js';
import AppException from '../../error/exception.js';
import Error from '../../error/this.js';
import type Goal from '../../goal/this.js';
import type Element from '../../screen/element/this.js';
import type App from '../../this.js';

/** What comes back to one who asked: each Data of it lands as it arrives. */
export default class Answer {
    /** How deep calls go that come in the answer to a call. */
    static readonly #deepest = 16;

    /** The one to what the person asked: this, or for a call that came in an answer, the one it came in. All they bring is one
     *  answer. */
    readonly first: Answer;

    /** When it was asked, on the page's own clock. */
    readonly started = performance.now();

    /** Whether the page already was at the goal's address when it was asked: back and forward move it first. */
    readonly #wasCurrent: boolean;
    readonly #depth: number;
    #isLanded = false;

    // one of its calls went too deep: it makes no more, or two in each answer would go on without end
    #isTooDeep = false;

    // the address it says its page is at, and whether it moved the page there
    #address: Goal | null = null;
    #isMoved = false;

    #isDropped = false;

    /** `goal`: whose address what it shows is at. `outer`: the answer in which this was asked for. */
    constructor(readonly goal: Goal, readonly asker: Element, outer: Answer | null = null) {
        this.first = outer?.first ?? this;
        this.#depth = outer === null ? 0 : outer.#depth + 1;
        this.#wasCurrent = goal.isCurrent;
        if (this.#depth > Answer.#deepest) this.first.#isTooDeep = true;
        if (this.first.#isTooDeep)
            throw new AppException(new Error(
                `${goal.path} isn't called: calls in the answers to calls go no deeper than ${Answer.#deepest}`, 'CallTooDeep', 508));
    }

    get app(): App { return this.asker.app; }

    /** The address what it shows is at. */
    get place(): Goal { return this.first.#address ?? this.goal; }

    /** Whether the page has left the address this was asked for. */
    get isLeft(): boolean { return this.#isMoved ? !this.place.isCurrent : this.#wasCurrent && !this.goal.isCurrent; }

    /** Whether the page it is about is gone: another is shown, and nothing it says is done there. */
    get isGone(): boolean { return !this.app.screen.page.shows(this.first); }

    /** Whether it is what the person goes on to: what an event runs is not. */
    get isNavigation(): boolean { return false; }

    /** Whether a page it brought was dropped, since the person had gone on. */
    get isDropped(): boolean { return this.#isDropped; }

    /** A page it brought is dropped: the rest of it is about that one. */
    drop(): void { this.#isDropped = true; }

    /** Moves the page to the address of `goal`, in place of the entry it stands on when `isReplaced`, unless the person has gone on.
     *  What it shows after is at that address; when another page is shown now, the move comes with it. */
    move(goal: Goal, isReplaced: boolean): void {
        goal.check();
        const { page } = this.app.screen;
        if (page.isPast(this.first)) return;
        this.first.#address = goal;
        if (this.isGone) return;
        page.move(this.first, goal, isReplaced);
        this.first.#isMoved = true;
    }

    /** Moves the page `count` steps through the browser's history (-1 is back, 1 forward, 0 loads it anew), unless the person has gone
     *  on or the page is gone. */
    step(count: number): void { if (!this.isGone && !this.app.screen.page.isPast(this.first)) history.go(count); }

    /** Lands `data` where the asker's answers go: the first in place of what is there, the ones after it behind it. */
    async land(data: Data): Promise<void> {
        await this.asker.target.land(this, this.first.#isLanded ? 'append' : 'replace', data);
        this.first.#isLanded = true;
    }

    /** `error` is part of the answer: it is shown with the asker. */
    fail(error: Error): Promise<void> { return this.asker.fail(error, this.first); }

    /** `data` arrived: it does what it is for, and what came of that is answered. One that can't land is a failure of its own, and
     *  is shown as that. */
    async arrived(data: Data): Promise<Data> {
        try { return await data.land(this); }
        catch (thrown) {
            const error = Error.from(thrown);
            await this.fail(error);
            return this.context.error(error);
        }
        finally { this.app.screen.error.stand(this.first); }   // a script or an event of it may have taken one away
    }

    // what arrives is the server's
    protected get context(): Context { return this.app.actor.service.context; }
}
