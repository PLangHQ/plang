using Verb = global::app.type.item.path.verb;

namespace app.module.permission;

/// <summary>
/// Gives an app permission on a path: the path's Data carrying a <c>permission</c> (<c>%x!permission%</c>: to whom and
/// which verbs), signed by this app's System with this app's key. It asks no one: a permission counts only when the app
/// the path is in signed it, so one given for a place outside this app counts for nothing.
/// </summary>
[Action("give", Cacheable = false)]
public partial class give : IContext
{
    /// <summary>The app it is for: its identity, kept by its public key alone.</summary>
    [IsNotNull]
    public partial data.@this<global::app.module.identity.Identity> Identity { get; init; }

    /// <summary>Where: a path holding a wildcard (<c>/data/**</c>) gives every path it matches, any other that path alone.</summary>
    [IsNotNull]
    public partial data.@this<global::app.type.item.path.@this> Path { get; init; }

    /// <summary>What it allows (read, write, delete, execute). None named: read.</summary>
    public partial data.@this<global::app.type.item.list.@this>? Verbs { get; init; }

    /// <summary>How long it is good; none: for ever.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    /// <summary>For the asking app's run alone: held in its memory while it runs, never stored.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this> Run { get; init; }

    /// <summary>The path, its permission on it, signed: the Data's signature holds who gave it and until when.</summary>
    public async Task<data.@this> Start()
    {
        // the identity, the path, the run and the verbs named are opened where the permission is born, each one given that
        // doesn't read failing the give with its own error; Expires rides on whole to the signer
        return await Identity.Use(identity => Path.Use(path => Run.Use(run => Verbs is { IsInitialized: true }
            ? Verbs.Use(named => Give(identity, path, named, run))
            : Give(identity, path, null, run))));
    }

    // the permission for identity on path, for the verbs named (none: read), for the run alone when run, signed
    private async Task<data.@this> Give(global::app.module.identity.Identity identity, global::app.type.item.path.@this path,
        global::app.type.item.list.@this? named, global::app.type.item.@bool.@this run)
    {
        var verbs = new HashSet<Verb>();
        foreach (var entry in named?.Items(Context) ?? [])
        {
            // each a choice of the verbs: one that names none of them fails the give with the choice's own error
            var read = await entry.As<global::app.type.item.choice.@this<Verb>>().Use(verb =>
            {
                verbs.Add(verb.Value);
                return Task.FromResult(Context.Ok());
            });
            if (!read.Success || read.Exits) return read;
        }
        if (verbs.Count == 0) verbs.Add(Verb.read);
        // an app's stores are given by no permission: none is born for a place there
        if (path.IsStore(Context.Filesystem)) return Context.Error(new global::app.error.StoreDenied(path, verbs.First()));
        // the path as it was handed, born in the view of the app it is for (the place its gate refused), its value its
        // text: the permission rides beside it, and the two are signed as they are, never re-formed in this app's view
        var given = Context.Ok<global::app.type.item.path.@this>(path);
        given.Properties["permission"] = new global::app.module.permission.type.permission.@this(identity, verbs,
            run.Value, Context.App.type.list[typeof(global::app.module.permission.type.permission.@this)]);
        // signed by this app's identity, in plang's store's view, where it is kept and read back: its signature
        // covers the same bytes there
        return await (await Context.App.actor.list.System.Identity(Context))
            .Use(me => me.Sign(given, global::app.View.Store, Expires, null, Context));
    }
}
