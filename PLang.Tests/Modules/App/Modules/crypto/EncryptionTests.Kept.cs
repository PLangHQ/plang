using System.Runtime.CompilerServices;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// What an app saved, kept as it left it: its store (the identity's row and the default key's) and an order it encrypted
/// with each algorithm, recorded 2026-12-30 with the first layer (v 1). What is saved today opens in years, so this goes
/// red when the layer, the bound bytes, the key's row or the signature over them moves. The files are never recorded
/// again to make it green: a new form is a new version beside this one. The two exceptions were before anything was saved
/// outside tests: the orders were made anew when the own part's word became <c>secret</c> (decision 36), and all of them,
/// the store too, when what is signed names its field <c>contract</c> (decision 55), and when the hash inside an own-key
/// value came to be over the data as it crosses. The orders and the store once more when what the app closes came to
/// lie under its key's word (decision 61). The store and the two orders once more when what plang keeps came to hold the
/// bytes that were signed, and nothing reads an older signature (signature-bytes, decision 7); and all of them, the password
/// one too, when the key came to sign the signer's words and no json (its decision 5). The keys are made-up test keys.
/// </summary>
public partial class EncryptionTests
{
    // the kept folder, beside this file
    private static string Kept([CallerFilePath] string here = "")
        => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here)!, "kept");

    [Test]
    [Arguments("xchacha20-poly1305")]
    [Arguments("aes-256-gcm")]
    public async Task AFileKeptFromTheFirstLayer_Opens(string algorithm)
    {
        if (algorithm == "aes-256-gcm" && !NSec.Cryptography.Aes256Gcm.IsSupported) return;
        // the app's folder is copied to: what is kept is never written to
        var store = System.IO.Directory.CreateDirectory(File(".data/setting", "kept")).FullName;
        System.IO.File.Copy(System.IO.Path.Combine(Kept(), "store.kept"),System.IO.Path.Combine(store, "data.sqlite"));
        System.IO.File.Copy(System.IO.Path.Combine(Kept(), algorithm + ".plang"), File(algorithm + ".plang", "kept"));
        _app = App("kept");
        await Assert.That(Layer("../kept/" + algorithm + ".plang")["type"]!.GetValue<string>()).IsEqualTo(algorithm);

        await Load(algorithm + ".plang", "back");

        await Holds("back");
    }

    // the order closed with a password, at the floor's numbers, by an app that is not this one: it opens with the password
    // and nothing of the store
    [Test]
    public async Task AFileKeptWithAPassword_Opens()
    {
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(Kept(), "password.plang"))).IsTrue()
            .Because("kept/password.plang is recorded once a password can close a value");
        System.IO.File.Copy(System.IO.Path.Combine(Kept(), "password.plang"), File("password.plang"));
        await Assert.That(Layer("password.plang")["part"]!.GetValue<string>()).IsEqualTo("argon2id");
        await Load("password.plang", "got");
        await Pw();

        await Open("got");

        await Holds("back");
    }
}
