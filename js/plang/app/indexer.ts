/** What `list` answers when a bracket selects from it: `app.goal["/product/list"]` is `app.goal.get("/product/list")`, as a C#
 *  indexer. A name that is a member of the list's own is that member. */
export default function indexer<T, L extends { get(name: string): T }>(list: L): L & { readonly [name: string]: T } {
    return new Proxy(list, {
        get(list, name) {
            if (typeof name === 'string' && !(name in list)) return list.get(name);
            const member: unknown = Reflect.get(list, name, list);
            return typeof member === 'function' ? member.bind(list) : member;
        },
    }) as L & { readonly [name: string]: T };
}
