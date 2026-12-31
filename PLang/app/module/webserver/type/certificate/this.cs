using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Disk = global::app.type.item.path.file.@this;
using Place = global::app.type.item.path.file.place.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;
using Verb = global::app.type.item.path.verb;

namespace app.module.webserver.type.certificate;

/// <summary>
/// The https certificate of a web server: the file it is in, with those between it and the one a browser trusts, and its
/// key's. The step that starts the server is the first to read them; from then on a visitor who connects has it asked, at
/// most once a second, whether they changed, and gets the new one once it and its key fit. Until then the one in use
/// stays, and the server's <c>error</c> channel is told why, once for each change. Nobody is asked for a permission then:
/// where one is missing, that is what is told. The key's characters are gone once they are read, and nothing tells them.
/// </summary>
public sealed class @this
{
    // how long what the files were is taken for those who connect, in milliseconds
    private const long Second = 1000;

    // no certificate comes near it: a file that does is none, and isn't read into memory
    private const int Most = 1024 * 1024;

    private readonly webserver.@this _webserver;
    private readonly global::app.actor.@this _actor;
    private readonly global::app.type.item.path.@this _file;
    private readonly global::app.type.item.path.@this _key;

    // what a visitor is shown, and where its key was read
    private volatile SslStreamCertificateContext? _context;
    private volatile string? _place;

    // the files as they were when they were last read, used or refused
    private (Stat File, Stat Key) _stat;

    // when the files were last asked about, on the machine's clock; never yet to come while somebody asks
    private long _asked;

    /// <summary>The certificate in <paramref name="file"/>, with the key in <paramref name="key"/>, not yet read: of
    /// <paramref name="webserver"/>, which <paramref name="actor"/> starts, and asks as.</summary>
    internal @this(webserver.@this webserver, global::app.type.item.path.@this file, global::app.type.item.path.@this key, global::app.actor.@this actor)
        => (_webserver, _file, _key, _actor) = (webserver, file, key, actor);

    /// <summary>Reads it, for the step <paramref name="context"/> runs; or why it can't be used, naming the file.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Read(global::app.actor.context.@this context)
    {
        foreach (var path in new[] { _file, _key })
            if (path is not Disk)
                return context.Error(new global::app.error.@this($"{path} is no file on this machine", "CertificateUnreadable", 400));
        // each is asked for once, and the key only when the certificate may be read
        var file = await See(_file, context);
        if (!file.allowed.Success) return file.allowed;
        var key = await See(_key, context);
        _stat = (file.stat, key.stat);
        System.Threading.Volatile.Write(ref _asked, System.Environment.TickCount64);
        return await Read(file.allowed, key.allowed, context);
    }

    /// <summary>What a visitor who connects is shown: the certificate, and those between it and the one a browser trusts.
    /// Made once for each certificate. One of those who come within a second asks whether it changed, and waits for the
    /// answer; the others are shown the one there is.</summary>
    public async System.Threading.Tasks.ValueTask<SslStreamCertificateContext> Context()
    {
        var asked = System.Threading.Volatile.Read(ref _asked);
        if (System.Environment.TickCount64 - asked >= Second
            && System.Threading.Interlocked.CompareExchange(ref _asked, long.MaxValue, asked) == asked) await Renew();
        return _context!;
    }

    // Reads it again when a file of it changed. The visitor who waits for it is let in, whatever goes wrong.
    private async System.Threading.Tasks.Task Renew()
    {
        var user = _webserver.App.actor.list.User;
        try
        {
            using var context = _actor.Context.Child(_actor, user.Context.CancellationToken);
            var file = await See(_file, context);
            var key = await See(_key, context);
            // kept before it is read: a file written meanwhile is another when it is next asked about
            if ((file.stat, key.stat) == _stat) return;
            _stat = (file.stat, key.stat);
            var read = await Read(file.allowed, key.allowed, context);
            if (read.Success) await Report();
            else await user.Channel.Report(user.Context.Error(new global::app.error.@this(
                $"the certificate of {_webserver} changed, and the new one can't be used, so the one before it stays: {read.Error!.Message}",
                "CertificateNotRenewed", 500) { list = [read.Error] }));
        }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            await user.Channel.Report(user.Context.Error(global::app.error.@this.FromException(ex)));
        }
        finally { System.Threading.Volatile.Write(ref _asked, System.Environment.TickCount64); }
    }

    /// <summary>Tells the server's <c>error</c> channel what a browser will mind of it: that it has run out or isn't good
    /// yet, or that it is for other names than the server's.</summary>
    internal async System.Threading.Tasks.Task Report()
    {
        var certificate = _context!.TargetCertificate;
        var user = _webserver.App.actor.list.User;
        var now = System.DateTime.Now;
        if (certificate.NotAfter < now) await Say($"has run out: it was good until {certificate.NotAfter:yyyy-MM-dd HH:mm}", "CertificateRunOut");
        if (certificate.NotBefore > now) await Say($"isn't good yet: it is from {certificate.NotBefore:yyyy-MM-dd HH:mm}", "CertificateNotYetGood");
        if (!_webserver.Name.IsAny && !certificate.MatchesHostname(_webserver.Name.Text))
            await Say($"is for another name than {_webserver.Name}: {string.Join(", ", certificate.Extensions.OfType<X509SubjectAlternativeNameExtension>().SelectMany(names => names.EnumerateDnsNames()))}",
                "CertificateOfAnotherName");

        System.Threading.Tasks.Task Say(string what, string key)
            => user.Channel.Report(user.Context.Error(new global::app.error.@this($"the certificate {_file} {what}. The web server runs, and a browser warns whoever comes", key, 500)));
    }

    /// <summary>Whether <paramref name="place"/> is its key: the file the one in use was read from, or the one its path leads
    /// to by now, which a renewal brought and nobody has connected since.</summary>
    internal bool IsKey(Place place, global::app.type.item.path.file.filesystem.@this filesystem)
        => new[] { _place, _key.Location(filesystem)?.Absolute }.Contains(place.Absolute, System.StringComparer.OrdinalIgnoreCase);

    // The certificate and the key in the places the gate allowed, shown from here on; or why they can't be used, and the
    // one in use stays.
    private async System.Threading.Tasks.Task<global::app.data.@this> Read(global::app.data.@this file, global::app.data.@this key,
        global::app.actor.context.@this context)
    {
        var (certificate, refused) = await Text(_file, file, context);
        if (certificate == null) return refused!;
        (var characters, refused) = await Text(_key, key, context);
        if (characters == null) return refused!;
        try
        {
            var all = new X509Certificate2Collection();
            try { all.ImportFromPem(certificate); }
            catch (CryptographicException) { all.Clear(); }
            if (all.Count == 0)
                return context.Error(new global::app.error.@this($"{_file} holds no certificate: it is a text file with a line -----BEGIN CERTIFICATE----- in it", "CertificateUnreadable", 400));
            if (System.MemoryExtensions.Contains(characters, "ENCRYPTED", System.StringComparison.Ordinal))
                return context.Error(new global::app.error.@this($"the key {_key} is locked with a password: a web server takes one that isn't", "KeyLocked", 400));
            X509Certificate2 first;
            // what .NET says of it isn't told on: it is about what the key's file holds
            try { first = X509Certificate2.CreateFromPem(certificate, characters); }
            catch (System.Exception ex) when (ex is CryptographicException or System.ArgumentException)
            {
                return context.Error(new global::app.error.@this($"{_key} is not the key of the certificate {_file}", "KeyRefused", 400));
            }
            // Windows answers no https with a key that is in memory only
            if (System.OperatingSystem.IsWindows())
                using (var memory = first) first = X509CertificateLoader.LoadPkcs12(memory.Export(X509ContentType.Pkcs12), null);
            all.RemoveAt(0);
            // what is missing between them is asked of nobody over the net
            _context = SslStreamCertificateContext.Create(first, all, offline: true);
            _place = (await key.Value() as Place)?.Absolute;
            return context.Ok();
        }
        finally { System.Array.Clear(characters); }
    }

    // What `path` is on the disk now: where it leads, and the file there, none when it isn't there or the app may not read
    // it; and what the gate said.
    private async System.Threading.Tasks.Task<(Stat stat, global::app.data.@this allowed)> See(global::app.type.item.path.@this path,
        global::app.actor.context.@this context)
    {
        var allowed = await Allowed(path, context);
        var stat = allowed.Success && await allowed.Value() is Place place ? await (await place.Stat(context)).Value() as StatInfo : null;
        return (new(path.Location(context.Filesystem)?.Absolute, stat?.Modified, stat?.Size?.Value), allowed);
    }

    // The characters of the file at `path`, in the place in `allowed`; or why there are none.
    private async System.Threading.Tasks.Task<(char[]? text, global::app.data.@this? refused)> Text(global::app.type.item.path.@this path,
        global::app.data.@this allowed, global::app.actor.context.@this context)
    {
        if (!allowed.Success) return (null, allowed);
        var (stream, refused) = await ((Disk)path).Open(allowed, context);
        if (stream == null) return (null, refused);
        await using var _ = stream;
        var bytes = new byte[System.Math.Min(stream.Length, Most)];
        try
        {
            var count = await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, context.CancellationToken);
            return (System.Text.Encoding.Latin1.GetChars(bytes, 0, count), null);
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    // The place the app may read `path` at, or why it may not. The step that starts the server may have a person asked for
    // it; once it runs nobody is there to answer, so the gate is asked only for what the app has a permission to already.
    private async System.Threading.Tasks.Task<global::app.data.@this> Allowed(global::app.type.item.path.@this path, global::app.actor.context.@this context)
    {
        if (_context != null)
        {
            if (path.Location(context.Filesystem) is not { } place) return context.Error(path.Loop);
            var (permission, missing) = context.App.Code.Get<global::app.module.permission.code.IPermission>();
            if (permission == null) return context.Error(missing!);
            var given = await permission.Check(new(context)
            {
                Path = context.Ok(place),
                Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
            });
            if (!given.Success) return given;
        }
        var allowed = await path.Authorize(Verb.read, context);
        // a question that waits has nobody to answer it before the port opens
        return allowed.Success && allowed.Exits ? context.Error(new global::app.error.PermissionDenied(path, Verb.read)) : allowed;
    }

    // What a file is on the disk at a moment.
    private readonly record struct Stat(string? Place, System.DateTime? Modified, long? Length);
}
