using Access = global::app.module.access.type.access.@this;

namespace app.module.access.code;

/// <summary>
/// The default access provider: each access the app was given is its own row in the app's store, its giver's signed Data
/// as the giver sent it, in its kind's table under each verb it allows and the place it names. A check reads the exact
/// row for its verb and path and walks the globs, and the list they make answers it.
/// </summary>
public sealed class Default : IAccess
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    // each carrier is opened where its value is used; a failed one is the answer as it is
    public async Task<global::app.data.@this> Check(global::app.data.@this<global::app.type.item.path.@this> path,
        global::app.data.@this<global::app.type.item.choice.@this<global::app.type.item.path.verb>> verb,
        global::app.actor.context.@this context)
        => await path.Use(place => verb.Use(async asked =>
        {
            var store = context.App.store;
            // the access to this place, found by its key, and every glob: a row that doesn't read is kept as it read,
            // and the check skips it; a table that can't be read is the answer
            var exact = await store.Get<Access>(global::app.module.access.type.access.exact.Rows, Access.Key(place, asked.Value, context));
            var globs = await store.GetAll<Access>(global::app.module.access.type.access.glob.Rows);
            if (!globs.Success) return globs;
            global::app.data.@this[] rows = [exact, .. (await globs.Value())!.Items(context)];
            return await new global::app.module.access.type.list(rows, context.App.type.list[typeof(global::app.module.access.type.list)])
                .Check(place, asked.Value, context);
        }));

    // the row is the Data as its giver signed it, kept in its kind's table under each verb it allows; saving writes it as
    // it is, so the giver's signature is the one it holds
    public async Task<global::app.data.@this> Keep(global::app.data.@this<Access> access, global::app.actor.context.@this context)
        => await access.Use(async given =>
        {
            if (given.Session)
                return context.Error(new global::app.error.@this(
                    $"an access to '{given.Path}' for this run only is never saved", "SessionAccessNotSaved", 400));
            foreach (var key in given.Keys(context))
                if (await context.App.store.Set(given.Table, key, access) is { Success: false } failed) return failed;
            return context.Ok();
        });
}
