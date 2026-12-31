using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace app.module.webserver.code;

/// <summary>Default webserver provider: ASP.NET's Kestrel, alone, without the rest of ASP.NET. The only file that knows it,
/// so an app that starts no server loads none of it.</summary>
public sealed class Kestrel : IWebserver
{
    public string Name { get; init; } = "kestrel";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }
    public System.TimeProvider Clock { get; init; } = System.TimeProvider.System;

    public type.listener.@this Listen(type.webserver.@this webserver, string? host, int port, type.certificate.@this? certificate)
        => new Listener(webserver, host, port, certificate);

    private sealed class Listener(type.webserver.@this webserver, string? host, int port, type.certificate.@this? certificate) : type.listener.@this
    {
        private KestrelServer? _server;
        private ServiceProvider? _service;
        private int _port = port;

        public override int Port => _port;

        public override async System.Threading.Tasks.Task<global::app.data.@this> Open(global::app.actor.context.@this context)
        {
            // it says nothing of what answers; and a first line that names another server than its Host is the server's to
            // judge, by the name in the line
            var options = new KestrelServerOptions { AddServerHeader = false, AllowHostHeaderOverride = true };
            // Kestrel's https asks for parts of its own, which only ASP.NET's own list of them has: no host is started
            if (certificate != null)
            {
                var builder = WebApplication.CreateEmptyBuilder(new());
                builder.WebHost.UseKestrelCore();
                options.ApplicationServices = _service = builder.Services.BuildServiceProvider();
            }
            // how much a request may send, and how long it may take over it, is the server's to hold
            options.Limits.MaxRequestBodySize = null;
            options.Limits.MinRequestBodyDataRate = null;
            // one that says nothing, before its first request or after an answer, and one that never ends its headers
            options.Limits.KeepAliveTimeout = options.Limits.RequestHeadersTimeout = System.TimeSpan.FromSeconds(30);
            if (host == null || string.Equals(host, "localhost", System.StringComparison.OrdinalIgnoreCase))
            {
                // a free port can't be asked for on both of this machine's own addresses at once
                if (port == 0) options.Listen(IPAddress.Loopback, 0, Http);
                else options.ListenLocalhost(port, Http);
            }
            else if (IPAddress.TryParse(host, out var address)) options.Listen(address, port, Http);
            else options.ListenAnyIP(port, Http);

            var log = NullLoggerFactory.Instance;
            var server = new KestrelServer(Options.Create(options), new SocketTransportFactory(Options.Create(new SocketTransportOptions()), log), log);
            try
            {
                // a request is a flow of its own, with nothing of the step that starts the server
                System.Threading.Tasks.Task starting;
                using (System.Threading.ExecutionContext.SuppressFlow())
                    starting = System.Threading.Tasks.Task.Run(() => server.StartAsync(new Application(webserver), default));
                await starting;
            }
            catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
            {
                server.Dispose();
                _service?.Dispose();
                return context.Error(ex.InnerException is AddressInUseException
                    ? new global::app.error.@this($"the port {port} is taken: another program, or another web server, listens on it", "PortTaken", 409)
                    : new global::app.error.@this($"the port {port} can't be opened: {ex.Message}", "PortRefused", 500) { Exception = ex });
            }
            _server = server;
            _port = BindingAddress.Parse(server.Features.Get<IServerAddressesFeature>()!.Addresses.First()).Port;
            return context.Ok();
        }

        public override async System.Threading.Tasks.Task Close(System.Threading.CancellationToken cut)
        {
            if (_server is not { } server) return;
            await server.StopAsync(cut);
            server.Dispose();
            _service?.Dispose();
        }

        private void Http(ListenOptions options)
        {
            options.Protocols = HttpProtocols.Http1;
            // counted before anything of it is read, and before its https is made
            options.Use(next => async connection =>
            {
                if (!webserver.Connection.Open()) { await connection.DisposeAsync(); return; }
                try { await next(connection); }
                finally { webserver.Connection.Close(); }
            });
            if (certificate != null)
                options.UseHttps(new TlsHandshakeCallbackOptions
                {
                    OnConnection = async _ => new() { ServerCertificateContext = await certificate.Context() },
                });
        }
    }

    // Each request Kestrel has read the head of, handed to the server.
    private sealed class Application(type.webserver.@this webserver) : IHttpApplication<IFeatureCollection>
    {
        public IFeatureCollection CreateContext(IFeatureCollection features) => features;

        public System.Threading.Tasks.Task ProcessRequestAsync(IFeatureCollection features)
            => webserver.Answer(new Message(features), new Answer(features));

        public void DisposeContext(IFeatureCollection features, System.Exception? exception) { }
    }

    private sealed class Message(IFeatureCollection features) : type.message.@this
    {
        private readonly IHttpRequestFeature _request = features.Get<IHttpRequestFeature>()!;

        public override string Method => _request.Method;
        public override string Target => _request.RawTarget;

        public override type.header.list.@this Header => _header
            ??= new(_request.Headers.SelectMany(header => header.Value, (header, value) => new KeyValuePair<string, string>(header.Key, value ?? "")));
        private type.header.list.@this? _header;

        public override long? Length => _request.Headers.ContentLength;
        public override IPAddress? Ip => features.Get<IHttpConnectionFeature>()?.RemoteIpAddress;
        public override bool IsSecure => features.Get<ITlsConnectionFeature>() != null;
        public override System.IO.Stream Body => _request.Body;
    }

    private sealed class Answer(IFeatureCollection features) : type.answer.@this
    {
        // taken at once: Kestrel uses the collection again for the connection's next request
        private readonly IHttpResponseFeature _head = features.Get<IHttpResponseFeature>()!;
        private readonly IHttpResponseBodyFeature _body = features.Get<IHttpResponseBodyFeature>()!;
        private readonly IHttpRequestLifetimeFeature _connection = features.Get<IHttpRequestLifetimeFeature>()!;

        protected override System.Threading.Tasks.Task Open(int status, IReadOnlyList<KeyValuePair<string, string>> header)
        {
            _head.StatusCode = status;
            foreach (var (name, value) in header) _head.Headers.Append(name, value);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        protected override async System.Threading.Tasks.Task Send(System.ReadOnlyMemory<byte> bytes, System.Threading.CancellationToken ct)
            => await _body.Writer.WriteAsync(bytes, ct);

        // asked while the request is answered only: the connection's next request has a sign of its own
        protected internal override bool IsGone => _connection.RequestAborted.IsCancellationRequested;

        protected override System.Threading.Tasks.Task Close() => _body.CompleteAsync();

        protected override void Cut() => _connection.Abort();
    }
}
