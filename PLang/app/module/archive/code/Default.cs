using Archive = global::app.module.archive.type.archive.@this;
using File = global::app.type.item.path.file.@this;
using Format = global::app.module.archive.type.archive.kind.@this;

namespace app.module.archive.code;

/// <summary>
/// The archive module's provider: it finds the format and hands it the stream — the format packs and unpacks itself,
/// the value says what it packs as, the archive says what it holds.
/// </summary>
public class Default : IArchive
{
    public string Name => "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    public async Task<data.@this> Pack(pack action)
    {
        var context = action.Context;
        // what is packed is the Data the step names — %user% itself, not the step's reference to it — so it unpacks
        // as itself, and the signature it is written in is over its own bytes
        var packing = await action.Value.Peek().Get(context) ?? action.Value;
        var value = await packing.Value();
        if (!packing.Success) return packing;
        var to = action.To == null || !action.To.IsInitialized ? null : await action.To.Value();
        if (action.To != null && action.To.IsInitialized && !action.To.Success) return action.To;
        if (to != null && to is not File)
            return context.Error(new global::app.error.ServiceError($"{to} is no file on this machine: an archive is packed to a file", "PackNeedsFile", 400));
        var setting = await context.Setting.Get<global::app.module.archive.setting.@this>();
        // none named, or an empty one, is the setting's
        var level = (action.Level == null ? null : await action.Level.Value())?.Value ?? setting.Level.Value;

        // the format named, else the one the archive's path ends in, else gzip
        var format = action.Format == null || !action.Format.IsInitialized ? null : (await action.Format.Value())?.Value;
        if (action.Format != null && action.Format.IsInitialized && !action.Format.Success) return action.Format;
        format ??= (to is File at ? new Archive(at, null, context).Format : null)
                   ?? (Format)context.App.type.list["archive"].kind["gzip"]!;

        if (to == null)
        {
            using var packed = new MemoryStream();
            var (result, held) = await format.Pack(packing, value!, packed, level, context);
            if (!result.Success || result.Exits) return result;
            return context.Ok(new Archive(packed.ToArray(), held!, context.App.type.list["archive"].Kinded(format.Name)));
        }

        // where it is written is asked first: only then is anything read, so one question is asked at a time
        var allowed = await to.Authorize(global::app.type.item.path.verb.write, context);
        if (!allowed.Success || allowed.Exits) return allowed;
        // written to the path as it is packed, never held whole; a pack that stops ends the pipe with a failure, so the
        // write puts nothing at the path and what was there stays
        var pipe = new System.IO.Pipelines.Pipe();
        var writing = Write((File)to, (global::app.type.item.path.file.place.@this)allowed.Peek(), pipe, context);
        data.@this answer;
        try { (answer, _) = await format.Pack(packing, value!, pipe.Writer.AsStream(leaveOpen: true), level, context); }
        catch (Exception ex)
        {
            await pipe.Writer.CompleteAsync(ex);
            await writing;
            throw;
        }
        var stopped = answer.Success && !answer.Exits ? null : new OperationCanceledException("the pack stopped");
        await pipe.Writer.CompleteAsync(stopped);
        data.@this file;
        try { file = await writing; }
        catch (OperationCanceledException) when (stopped != null) { return answer; }
        return file;
    }

    // the pipe's bytes written at the place allowed, as they come; once they all are — or the disk refused them — the
    // pipe's reading end is done, so the pack never waits on a reader that left
    private async Task<data.@this> Write(File to, global::app.type.item.path.file.place.@this place, System.IO.Pipelines.Pipe pipe, global::app.actor.context.@this context)
    {
        try
        {
            await using var from = pipe.Reader.AsStream();
            return await to.Write(place, from, context);
        }
        finally
        {
            await pipe.Reader.CompleteAsync();
        }
    }

    public async Task<data.@this> Unpack(unpack action)
    {
        var context = action.Context;
        var archive = await action.Value.Value();
        if (!action.Value.Success) return action.Value;
        var into = action.Into == null || !action.Into.IsInitialized ? null : await action.Into.Value();
        if (action.Into != null && action.Into.IsInitialized && !action.Into.Success) return action.Into;
        if (into != null && into is not File)
            return context.Error(new global::app.error.ServiceError($"{into} is no folder on this machine: an archive unpacks into a folder", "UnpackNeedsFolder", 400));
        // none named, or an empty one, is the setting's
        var max = (action.Max == null ? null : await action.Max.Value())
            ?? (await context.Setting.Get<global::app.module.archive.setting.@this>()).Max;
        if (action.Max != null && action.Max.IsInitialized && !action.Max.Success) return action.Max;
        var named = action.Format == null || !action.Format.IsInitialized ? null : (await action.Format.Value())?.Value;
        if (action.Format != null && action.Format.IsInitialized && !action.Format.Success) return action.Format;

        var (stream, refused) = await archive!.Open(context);
        if (stream == null) return refused!;
        await using var start = new peeked(stream);
        // the format named, else the archive's own, else the one its first bytes are
        var format = named ?? archive.Format
            ?? (context.App.type.list["archive"].kind as global::app.type.kind.empty.@this)?.Kinds.OfType<Format>().FirstOrDefault(k => k.Reads(start.Start));
        if (format == null)
            return context.Error(new global::app.error.ServiceError(
                $"no archive format reads {archive.At?.Raw ?? "this archive"} (its first bytes are {Convert.ToHexString(start.Start)}): gzip, tar, tar.gz, zip and brotli are read — name it (as tar.gz) if it is one of them",
                "UnpackNotSupported", 415));
        return await format.Unpack(start, archive.Held, into as File, max, context);
    }
}
