/**
 * What the app keeps in this browser, in IndexedDB. A browser that refuses site data (some locked-down ones never even answer)
 * keeps it for as long as the page is open, so the page still works.
 */
export default class Store {
    static readonly #name = 'plang';
    static readonly #patience = 3000;

    readonly #memory = new Map<string, unknown>();
    #database: Promise<IDBDatabase | null> | null = null;

    /** What `table` keeps under `key`, or null. */
    async get<T>(table: string, key: string): Promise<T | null> {
        const kept = await this.#ask('readonly', rows => rows.get([table, key]));
        return (kept ?? this.#memory.get(`${table}/${key}`) ?? null) as T | null;
    }

    /** Keeps `value` under `key` unless something is kept there, and answers what is: two tabs that add at once agree. */
    async add<T>(table: string, key: string, value: T): Promise<T> {
        try {
            const isKept = await this.#ask('readwrite', rows => {
                const count = rows.count([table, key]);
                count.onsuccess = () => { if (count.result === 0) rows.add(value, [table, key]); };
                return count;
            });
            if (isKept === undefined) this.#memory.set(`${table}/${key}`, value);
        }
        catch { this.#memory.set(`${table}/${key}`, value); }   // a browser that opens the database and won't write to it
        return await this.get<T>(table, key) ?? value;
    }

    // what `ask` asks of the rows, once the whole transaction is done; undefined when there is no database
    async #ask<T>(mode: IDBTransactionMode, ask: (rows: IDBObjectStore) => IDBRequest<T>): Promise<T | undefined> {
        const database = await (this.#database ??= Store.#open());
        if (database === null) return undefined;
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(Store.#name, mode);
            const request = ask(transaction.objectStore(Store.#name));
            transaction.oncomplete = () => resolve(request.result);
            transaction.onabort = () => reject(transaction.error);
        });
    }

    static #open(): Promise<IDBDatabase | null> {
        return new Promise(resolve => {
            const none = () => resolve(null);
            setTimeout(none, Store.#patience);
            try {
                const request = indexedDB.open(Store.#name, 1);
                request.onupgradeneeded = () => request.result.createObjectStore(Store.#name);
                request.onsuccess = () => resolve(request.result);
                request.onerror = none;
            }
            catch { none(); }
        });
    }
}
