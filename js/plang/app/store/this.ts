import AppException from '../error/exception.js';
import Error from '../error/this.js';

/**
 * What the app keeps in this browser, in IndexedDB. A browser that refuses site data keeps it for as long as the page is open,
 * so the page still works. One whose database is there but doesn't open fails the ask: what is kept there may be the user's key,
 * and "nothing is kept" would make them somebody else.
 */
export default class Store {
    static readonly #name = 'plang';
    static readonly #patience = 3000;

    readonly #memory = new Map<string, unknown>();
    #opening: Promise<IDBDatabase | null> | null = null;

    /** What `table` keeps under `key`, or null. */
    async get<T>(table: string, key: string): Promise<T | null> {
        const value = await this.#ask(await this.#open(), 'readonly', rows => rows.get([table, key]));
        return (value ?? this.#memory.get(`${table}/${key}`) ?? null) as T | null;
    }

    /** Keeps `value` under `key` unless something is kept there, and answers what is: two tabs that add at once agree. */
    async add<T>(table: string, key: string, value: T): Promise<T> {
        const database = await this.#open();
        try {
            await this.#ask(database, 'readwrite', rows => {
                const count = rows.count([table, key]);
                count.onsuccess = () => { if (count.result === 0) rows.add(value, [table, key]); };
                return count;
            });
        }
        catch { /* a browser that opens the database and won't write to it: memory keeps the value */ }
        const kept = await this.#ask(database, 'readonly', rows => rows.get([table, key]));
        if (kept !== undefined) return kept as T;
        const name = `${table}/${key}`;
        if (!this.#memory.has(name)) this.#memory.set(name, value);
        return this.#memory.get(name) as T;
    }

    // what `ask` asks of the rows, once the whole transaction is done; undefined when there is no database
    async #ask<T>(database: IDBDatabase | null, mode: IDBTransactionMode, ask: (rows: IDBObjectStore) => IDBRequest<T>): Promise<T | undefined> {
        if (database === null) return undefined;
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(Store.#name, mode);
            const request = ask(transaction.objectStore(Store.#name));
            transaction.oncomplete = () => resolve(request.result);
            transaction.onabort = () => reject(transaction.error);
        });
    }

    // the database, or null where the browser refuses one. An ask waits only so long; the opening goes on, for the next ask
    #open(): Promise<IDBDatabase | null> {
        this.#opening ??= this.#request().catch((thrown: unknown) => {
            this.#opening = null;
            throw thrown;
        });
        return Promise.race([this.#opening, new Promise<never>((_, reject) =>
            setTimeout(() => reject(Store.#unavailable('it does not answer')), Store.#patience))]);
    }

    async #request(): Promise<IDBDatabase | null> {
        let request: IDBOpenDBRequest;
        try { request = indexedDB.open(Store.#name, 1); }
        catch { return null; }
        return new Promise((resolve, reject) => {
            request.onupgradeneeded = () => request.result.createObjectStore(Store.#name);
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(Store.#unavailable(String(request.error)));
        });
    }

    static #unavailable(reason: string): AppException {
        return new AppException(new Error(`this browser's database can't be opened: ${reason}`, 'StoreUnavailable', 503));
    }
}
