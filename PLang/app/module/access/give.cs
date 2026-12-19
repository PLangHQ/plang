using Verb = global::app.type.item.path.verb;

namespace app.module.access;

/// <summary>
/// Gives an app access to a path, signed by this app's System with this app's key. Anyone may run it: an access is good
/// only when the app the path is in signed it, so giving what isn't this app's gives nothing.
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

    /// <summary>For the run only, never saved.</summary>
    [Default(false)]
    public partial data.@this<global::app.type.item.@bool.@this>? Session { get; init; }

    /// <summary>How long it is good; none: for ever.</summary>
    public partial data.@this<global::app.type.item.duration.@this>? Expires { get; init; }

    /// <summary>The access, signed: the Data carrying it holds who gave it and until when.</summary>
    public async Task<data.@this> Start()
        // the identity and the path are opened where the access is born, its kind decided by its path; Expires rides
        // on whole to the signer
        => await Identity.Use(identity => Path.Use(async path =>
        {
            var verbs = new HashSet<Verb>();
            var named = Verbs == null ? null : await Verbs.Value();
            foreach (var entry in named?.Items(Context) ?? [])
            {
                var word = (await entry.Value())?.ToString();
                if (!System.Enum.TryParse<Verb>(word, ignoreCase: true, out var verb) || !System.Enum.IsDefined(verb))
                    return Context.Error(new global::app.error.@this(
                        $"'{word}' is no verb an access gives: read, write, delete or execute", "UnknownVerb", 400));
                verbs.Add(verb);
            }
            if (verbs.Count == 0) verbs.Add(Verb.read);
            // the entry the path names, as the gate names places (a file's on the disk: //tmp/x is /tmp/x, its folder's
            // links followed): a link given is that link, never where it leads
            if (path.Spot(Context.Filesystem) is not { } place) return Context.Error(path.Loop);
            var session = Session == null ? null : await Session.Value();
            var access = global::app.module.access.type.access.@this.Of(identity, place, verbs, session?.Value == true, Context);
            return await new global::app.goal.step.action.composed.@this(
                new global::app.module.signing.sign(Context) { Data = Context.Ok<global::app.module.access.type.access.@this>(access), Expires = Expires },
                Context).Start(Context);
        }));
}
