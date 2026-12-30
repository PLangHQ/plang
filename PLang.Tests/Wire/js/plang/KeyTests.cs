namespace PLang.Tests.Js;

/// <summary>The user's key: made at the first need, kept, Ed25519 (P-384 where the browser has none), never readable.</summary>
[ParallelLimiter<Browsers>]
public class KeyTests
{
    // signs a text and answers the signature's algorithm and identity (the public key)
    private const string Sign = """
        const signed = await plang.sign(plang.app.actor.user.context.ok('hello'));
        return signed.signature.algorithm + '|' + await signed.signature.identity.key();
        """;

    private const string Databases = "return (await indexedDB.databases()).length";

    [Test]
    public async Task TheKey_IsMadeAtTheFirstNeed()
    {
        await using var page = await Page.Open();
        await page.Evaluate("await plang.write(plang.app.actor.user.context.ok('hello'))");
        await Assert.That((await page.Evaluate(Databases)).GetInt32()).IsEqualTo(0);

        await page.Evaluate(Sign);

        await Assert.That((await page.Evaluate(Databases)).GetInt32()).IsGreaterThan(0);
    }

    [Test]
    public async Task TheKey_IsTheSame_AfterAReload()
    {
        await using var page = await Page.Open();
        var first = await page.Text(Sign);

        await page.Load();

        await Assert.That(await page.Text(Sign)).IsEqualTo(first);
    }

    // two asks at once, before there is a key, are one key
    [Test]
    public async Task TwoSignsAtOnce_AreOneKey()
    {
        await using var page = await Page.Open();
        var holds = await page.Holds("""
            const user = plang.app.actor.user;
            const [a, b] = await Promise.all([plang.sign(user.context.ok('a')), plang.sign(user.context.ok('b'))]);
            return await a.signature.identity.key() === await b.signature.identity.key();
            """);
        await Assert.That(holds).IsTrue();
    }

    // a browser that refuses site data still signs, with one key for as long as the page is open
    [Test]
    public async Task ABrowserThatKeepsNothing_SignsWithOneKey()
    {
        await using var page = await Page.Open();
        var holds = await page.Holds("""
            IDBFactory.prototype.open = () => { throw new DOMException('no site data', 'SecurityError'); };
            const user = plang.app.actor.user;
            const a = await plang.sign(user.context.ok('a'));
            const b = await plang.sign(user.context.ok('b'));
            return await a.signature.identity.key() === await b.signature.identity.key();
            """);
        await Assert.That(holds).IsTrue();
    }

    [Test]
    public async Task TheKey_IsEd25519_WhereTheBrowserHasIt()
    {
        await using var page = await Page.Open();
        var said = (await page.Text(Sign)).Split('|');

        await Assert.That(said[0]).IsEqualTo("ed25519");
        // the identity is the public key itself: 32 bytes, as plang writes one
        await Assert.That(System.Buffers.Text.Base64Url.DecodeFromChars(said[1]).Length).IsEqualTo(32);
    }

    [Test]
    public async Task TheKey_IsP384_WhereTheBrowserHasNoEd25519()
    {
        await using var page = await Page.Open(withoutEd25519: true);
        var said = (await page.Text(Sign)).Split('|');

        await Assert.That(said[0]).IsEqualTo("p384");
        await Assert.That(said[1]).IsNotEmpty();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThePrivateKey_CanNotBeReadOut(bool withoutEd25519)
    {
        await using var page = await Page.Open(withoutEd25519);
        await page.Evaluate(Sign);

        // everything the page's origin keeps, walked for keys
        var said = await page.Text("""
            const keys = [], text = [];
            const walk = value => {
                if (value instanceof CryptoKey) keys.push(value);
                else if (value && typeof value === 'object') {
                    if ('d' in value && 'kty' in value) text.push('a jwk with its private part');
                    Object.values(value).forEach(walk);
                }
            };
            for (const { name } of await indexedDB.databases()) {
                const db = await new Promise((ok, no) => { const r = indexedDB.open(name); r.onsuccess = () => ok(r.result); r.onerror = () => no(r.error); });
                for (const store of db.objectStoreNames) {
                    const all = await new Promise((ok, no) => { const r = db.transaction(store).objectStore(store).getAll(); r.onsuccess = () => ok(r.result); r.onerror = () => no(r.error); });
                    all.forEach(walk);
                }
                db.close();
            }
            const secret = keys.filter(k => k.type === 'private');
            if (secret.length === 0) return 'no private key is kept';
            for (const key of secret) {
                if (key.extractable) return 'the private key is extractable';
                for (const format of ['pkcs8', 'jwk'])
                    try { await crypto.subtle.exportKey(format, key); return 'the private key was exported as ' + format; } catch { }
            }
            if (localStorage.length + sessionStorage.length > 0) return 'something is kept in web storage';
            return text.join() || 'closed';
            """);
        await Assert.That(said).IsEqualTo("closed");
    }
}
