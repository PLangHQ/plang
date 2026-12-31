using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>A certificate made as the test runs, signed by a middle one that a root nobody trusts signed. It is for
/// <c>plang.test</c> and <c>www.plang.test</c> unless told otherwise, good from yesterday and for 90 days.</summary>
internal sealed class MadeCertificate
{
    private static readonly ECDsa RootKey = ECDsa.Create(ECCurve.NamedCurves.nistP256), MiddleKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private static readonly X509Certificate2 Root = Authority("made up root", RootKey, null);

    /// <summary>The one between it and the root.</summary>
    internal static readonly X509Certificate2 Middle = Authority("made up middle", MiddleKey, Root);

    private readonly ECDsa _key;
    private readonly X509Certificate2 _certificate;

    internal MadeCertificate(string name = "plang.test", ECDsa? key = null, int from = -1, int to = 90)
    {
        _key = key ?? ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN={name}", _key, HashAlgorithmName.SHA256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName(name);
        names.AddDnsName("www." + name);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        using var signer = Middle.CopyWithPrivateKey(MiddleKey);
        _certificate = request.Create(signer, System.DateTimeOffset.Now.AddDays(from), System.DateTimeOffset.Now.AddDays(to), RandomNumberGenerator.GetBytes(16));
    }

    private static X509Certificate2 Authority(string name, ECDsa key, X509Certificate2? by)
    {
        var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        var (from, to) = (System.DateTimeOffset.Now.AddYears(-5), System.DateTimeOffset.Now.AddYears(5));
        if (by == null) return request.CreateSelfSigned(from, to);
        using var signer = by.HasPrivateKey ? null : by.CopyWithPrivateKey(RootKey);
        return request.Create(signer ?? by, by.NotBefore, by.NotAfter, RandomNumberGenerator.GetBytes(16));
    }

    /// <summary>What tells it from any other.</summary>
    internal string Print => _certificate.Thumbprint;

    /// <summary>Its file: itself, then the middle one.</summary>
    internal string Text => _certificate.ExportCertificatePem() + "\n" + Middle.ExportCertificatePem() + "\n";

    /// <summary>Its key's file.</summary>
    internal string Key => _key.ExportPkcs8PrivateKeyPem() + "\n";

    /// <summary>Its key's file, locked with a password.</summary>
    internal string Locked => _key.ExportEncryptedPkcs8PrivateKeyPem("made up", new PbeParameters(PbeEncryptionAlgorithm.Aes128Cbc, HashAlgorithmName.SHA256, 1000)) + "\n";

    /// <summary>Another one for the same key.</summary>
    internal MadeCertificate Again() => new(key: _key);

    /// <summary>Whether <paramref name="text"/> has anything of the key in it, as it is or as json has it.</summary>
    internal bool IsIn(string text) => Key.Split('\n').Where(line => line.Length > 20 && !line.StartsWith('-'))
        .Any(text.Replace("\\u002B", "+").Contains);
}
