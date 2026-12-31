namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a static file is sent as: its type, whether the browser has it already, the part it asked for, packed or
/// not, and streamed from the disk.</summary>
public class FileSentTests : ServerFixture
{
    // its own type, utf-8 said where it is text; a name with no known ending is application/octet-stream
    [Test]
    [Arguments("page.html", "text/html; charset=utf-8")]
    [Arguments("site.css", "text/css; charset=utf-8")]
    [Arguments("app.js", "text/javascript; charset=utf-8")]
    [Arguments("data.json", "application/json; charset=utf-8")]
    [Arguments("icon.svg", "image/svg+xml; charset=utf-8")]
    [Arguments("logo.png", "image/png")]
    [Arguments("film.mp4", "video/mp4")]
    [Arguments("terms.pdf", "application/pdf")]
    [Arguments("thing.xyzzy", "application/octet-stream")]
    [Arguments("noending", "application/octet-stream")]
    public async Task AFile_IsSentAsItsType(string name, string type) => Assert.Fail("Not implemented");

    // an empty file, and a name with a space, é, # or % in it (asked percent-encoded): sent, byte for byte
    [Test]
    [Arguments("empty.txt")]
    [Arguments("two words.txt")]
    [Arguments("café.txt")]
    [Arguments("a#b.txt")]
    [Arguments("100%.txt")]
    public async Task AnEmptyFileOrAnOddName_IsSent(string name) => Assert.Fail("Not implemented");

    // 304 with no body for the tag it was given, among several, and for *; the whole file for another; If-Modified-Since
    // of the file's time is a 304; one that doesn't read is the whole file; where the two disagree, the tag decides
    [Test]
    [Arguments("its tag", 304)]
    [Arguments("several tags, its own among them", 304)]
    [Arguments("*", 304)]
    [Arguments("another tag", 200)]
    [Arguments("If-Modified-Since its time", 304)]
    [Arguments("If-Modified-Since before its time", 200)]
    [Arguments("If-Modified-Since that is no date", 200)]
    [Arguments("its tag, and an older date", 304)]
    [Arguments("another tag, and its time", 200)]
    public async Task AFileTheBrowserHas_Is304_AndTheTagDecides(string header, int status) => Assert.Fail("Not implemented");

    // sent anew with a new tag, also when its size is the same
    [Test]
    [Arguments("another size")]
    [Arguments("the same size")]
    public async Task AChangedFile_IsSentAnew_WithANewTag(string change) => Assert.Fail("Not implemented");

    // no cache: the browser asks each time; cache 30 days: max-age=2592000; with an event on the file's address,
    // private in both
    [Test]
    [Arguments(null, false)]
    [Arguments("30d", false)]
    [Arguments(null, true)]
    [Arguments("30d", true)]
    public async Task CacheSaysHowLongTheBrowserKeepsIt_PrivateWhenGuarded(string? cache, bool guarded) => Assert.Fail("Not implemented");

    // 206 with that part
    [Test]
    [Arguments("bytes=0-99")]
    [Arguments("bytes=100-")]
    [Arguments("bytes=-100")]
    [Arguments("bytes=100-99999")]
    public async Task APartAskedFor_Is206_WithThatPart(string range) => Assert.Fail("Not implemented");

    // a start after the file's end: 416, with the length
    [Test]
    public async Task APartThatStartsAfterTheEnd_Is416_WithTheLength() => Assert.Fail("Not implemented");

    // several parts, or one that doesn't read (a number too long to hold too): the whole file, 200
    [Test]
    [Arguments("bytes=0-1,5-6")]
    [Arguments("bytes=abc")]
    [Arguments("bytes=9-3")]
    [Arguments("bytes=99999999999999999999-")]
    [Arguments("lines=1-2")]
    public async Task SeveralPartsOrOneThatDoesntRead_IsTheWholeFile(string range) => Assert.Fail("Not implemented");

    // If-Range that fits gives the part, one that doesn't the whole file
    [Test]
    [Arguments(true, 206)]
    [Arguments(false, 200)]
    public async Task IfRange_GivesThePartOnlyWhenItFits(bool fits, int status) => Assert.Fail("Not implemented");

    // a text file, asked with gzip or br, is packed, has another tag and unpacks to the file
    [Test]
    [Arguments("gzip")]
    [Arguments("br")]
    public async Task ATextFile_IsPacked_ForWhoTakesIt(string encoding) => Assert.Fail("Not implemented");

    // as it is: no Accept-Encoding, q=0, a picture, a part of a text file; Vary is said wherever packing could have
    // changed the answer
    [Test]
    [Arguments("neither taken", true)]
    [Arguments("q=0", true)]
    [Arguments("a picture", false)]
    [Arguments("a part of a text file", true)]
    public async Task OtherwiseAFile_IsSentAsItIs_WithVaryWherePackingCouldHave(string asked, bool vary) => Assert.Fail("Not implemented");

    // 200 MB, made in the test and deleted: what is allocated while it is sent stays a few MB
    [Test]
    public async Task ABigFile_IsNeverHeldInMemory() => Assert.Fail("Not implemented");

    // request.timeout set small and the file read slowly: sent whole
    [Test]
    public async Task AFileThatTakesLongerThanTheTimeout_IsSentWhole() => Assert.Fail("Not implemented");

    // a visitor leaves in the middle: the file can be deleted, and the server answers the next
    [Test]
    public async Task AVisitorWhoLeaves_TheFileIsLetGo() => Assert.Fail("Not implemented");

    // what is held after 3,000 files, against after 300, doesn't grow
    [Test]
    public async Task HeldMemory_DoesntGrowWithTheFilesSent() => Assert.Fail("Not implemented");
}
