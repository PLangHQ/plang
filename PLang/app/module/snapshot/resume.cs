namespace app.module.snapshot;

/// <summary>
/// PLang's <c>- resume %snap%</c> verb. The parameter is declared
/// <c>Data&lt;snapshot.@this&gt;</c>, so the runtime converts whatever
/// <c>%snap%</c> holds — typically the wire bytes just read off disk — into the
/// snapshot object at the action boundary (the lazy-param <c>As&lt;T&gt;</c>
/// path → <c>snapshot.@this.Create</c>, which reads the wire through the plang
/// serializer). Read stays dumb; the type-driven rebuild is pulled here by
/// declaring the type.
///
/// <para>A run goes on only from a snapshot this app signed, as it was saved: one whose signature doesn't verify (a
/// changed value, a moved view) never got past its read; one with no signature, one whose signature is past its end now,
/// or one signed by an identity that is not one of the app's own (another app's, or an archived one), is refused here
/// before anything is restored.</para>
///
/// <para>Every resume comes through here (<c>start %callback%</c> too), so every one is checked. The run goes on in an
/// app of its own, a sub app of the asker's (<see cref="global::app.snapshot.@this.Resume"/>), from the captured
/// position — deterministic, no live LLM — and the asker's own memory is never touched: the step answers what the run
/// answers.</para>
/// </summary>
[Action("resume", Cacheable = false)]
public partial class resume : IContext
{
    /// <summary>The snapshot to replay. Converted from the read bytes on access.</summary>
    [IsNotNull]
    public partial data.@this<global::app.snapshot.@this> Snapshot { get; init; }

    /// <summary>Runs on its own (<c>resume %snapshot%, don't wait</c>): the resume answers a <c>task</c> at once and the
    /// step goes on; the task's wait gives what the run answers. Left out, the run goes on to its end first.</summary>
    public partial data.@this<global::app.type.item.parallel.@this>? Parallel { get; init; }

    /// <summary>Resumes the snapshot once its signature says this app saved it as it is. A value that isn't one is the
    /// answer: the typed ask's own reason when it gave one, else that it holds none (a text its reader reads as nothing)
    /// and the step that reads a snapshot from text.</summary>
    public async Task<data.@this> Start()
    {
        if (await Refusal() is { } refused) return refused;
        if (await Snapshot.Value() is { } snap) return await snap.Resume(Context, Parallel);
        if (Snapshot.Error is { } error) return Context.Error(error);
        return Context.Error(new global::app.error.@this(
            $"%{Snapshot.Name}% holds no snapshot: read one where it is kept, in a .plang file (`read file 'run.plang', write to %{Snapshot.Name}%`)",
            "NoSnapshot", 400));
    }

    // Why the snapshot can't be resumed, or null when this app signed it as it is.
    private async Task<data.@this?> Refusal()
    {
        // what the step gives, as it is now: a %variable% is the signed Data it holds
        var snapshot = await Snapshot.Follow(Context);
        // one that isn't there, or can't be read, says so: it isn't one that was never signed
        if (snapshot is { Success: false }) return snapshot;
        if (snapshot?.Signature?.First is not { } signature)
            return Context.Error(new global::app.error.@this(
                $"%{Snapshot.Name}% is not signed: a run goes on only from a snapshot this app saved (`save snapshot`), kept in a .plang file or a db row",
                "SnapshotUnsigned", 403));
        // its end is asked now: a snapshot held in memory sits there past its read
        if ((await signature.Expired(Context)).Value)
            return Context.Error(new global::app.error.@this(
                $"%{Snapshot.Name}%'s signature has expired: a run goes on only from a snapshot whose signature is still good",
                "Expired", 403));
        // one that asserts a contract is for something else: what the app encrypts it signs, whoever's it was
        if (!await signature.Asserts(null, Context))
            return Context.Error(new global::app.error.@this(
                $"%{Snapshot.Name}% is signed with a contract: a run goes on only from a snapshot signed as this app saved it",
                "SnapshotNotTheApps", 403));

        var (identities, missing) = Context.App.Code.Get<global::app.module.identity.code.IIdentity>();
        if (identities == null) return Context.Error(missing!);
        // the app's identities in use: the one it signs as now, and every other (a rotated default still opens what it
        // signed); an archived one's snapshot goes on nowhere
        var listed = await identities.List(Context);
        if (await listed.Value() is not { } list) return listed;
        // every one who signed it, and who sent it: what the app saved comes from nobody else, whoever made it
        foreach (var each in snapshot.Signature.All.Append(snapshot.Sender ?? signature))
            if (!(await list.Contains(each.Identity, Context)).Value)
                return Context.Error(new global::app.error.@this(
                    $"%{Snapshot.Name}% was signed or sent by '{each.Identity}', which is none of this app's identities: a snapshot goes on only in the app that saved it",
                    "SnapshotNotTheApps", 403));
        return null;
    }
}
