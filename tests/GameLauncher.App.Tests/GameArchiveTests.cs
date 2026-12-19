using System.IO.Compression;
namespace GameLauncher.App.Tests;
public class GameArchiveTests
{
    [Theory]
    [InlineData("game/data.txt",true)]
    [InlineData("../outside.txt",false)]
    [InlineData("C:/outside.txt",false)]
    [InlineData("game/file:other",false)]
    public void ExtractsOnlyInsideNewFolder(string entry,bool ok)
    {
        using var lib=new TempLibrary();
        var file=Path.Combine(lib.Root,"My Game.zip");
        using(var zip=ZipFile.Open(file,ZipArchiveMode.Create)){
            using var output=new StreamWriter(zip.CreateEntry(entry).Open());
            output.Write("test");
        }
        if(ok){
            var folder=GameArchive.Extract(file,lib.Root);
            Assert.Equal("test",File.ReadAllText(Path.Combine(folder,entry)));
            Assert.Throws<IOException>(()=>GameArchive.Extract(file,lib.Root));
        }else{
            Assert.Throws<InvalidDataException>(()=>GameArchive.Extract(file,lib.Root));
            Assert.False(Directory.Exists(Path.Combine(lib.Root,"My Game")));
        }
        Assert.True(File.Exists(file));
    }
    [Theory]
    [InlineData("rar", "UmFyIRoHAQAzkrXlCgEFBgAFAQGAgAAeqAteJgIDC4gABIgAICMkE02AAAAKc2FtcGxlLnR4dAoDAqi54QEjj90Bc2FtcGxlDQodd1ZRAwUEAA==")]
    [InlineData("7z", "N3q8ryccAANtJ3xhCgAAAAAAAABmAAAAAAAAAKKmslkrTswtyEnl5QIAAQQGAAEJCgAHCwEAAQMEAQgMCAAICgEjJBNNAAAFAREXAHMAYQBtAHAAbABlAC4AdAB4AHQAAAAUCgEAqLnhASOP3QESCgEAqLnhASOP3QETCgEAF/TqASOP3QEVBgEAIIC2gQAA")]
    public void RealFormats(string extension,string sample)
    {
        using var lib=new TempLibrary();
        var file=Path.Combine(lib.Root,"Sample."+extension);
        File.WriteAllBytes(file,Convert.FromBase64String(sample));
        var folder=GameArchive.Extract(file,lib.Root);
        Assert.Equal("sample",File.ReadAllText(Path.Combine(folder,"sample.txt")).Trim());
    }
    [Fact]
    public void EncryptedRarChecksPasswordBeforePublishing()
    {
        using var lib=new TempLibrary();
        var file=Path.Combine(lib.Root,"Secret.rar");
        File.WriteAllBytes(file,Convert.FromBase64String("UmFyIRoHAQAzkrXlCgEFBgAFAQGAgADPNRd5VwIDPKAABIgAIGc9XqWAAwAKc2FtcGxlLnR4dDABAAMP1gtanRUIs7Yi/9a9pUAG1IEIsxegF9p2ANkTvUWLuLtyW+Jm3cFnCjKdYP8KAwKoueEBI4/dAfc/7xUr2XUlB0qf+cJwlilV+1cUcYnHm1Erfbi+zZo8HXdWUQMFBAA="));
        Assert.ThrowsAny<Exception>(()=>GameArchive.Extract(file,lib.Root));
        Assert.ThrowsAny<Exception>(()=>GameArchive.Extract(file,lib.Root,password:"wrong"));
        Assert.False(Directory.Exists(Path.Combine(lib.Root,"Secret")));
        bool encrypted=false;
        var result=GameArchive.Extract(file,lib.Root,password:"TestArchive42",encrypted:()=>encrypted=true);
        Assert.True(encrypted);
        Assert.Equal("sample",File.ReadAllText(Path.Combine(result,"sample.txt")).Trim());
    }
    [Fact]
    public void SourceHintFromArchiveName()
    {
        Assert.Equal("example.com",ArchiveVault.Detect("[Example.com] Sample.rar"));
        Assert.Equal("",ArchiveVault.Detect("Unlabelled.zip"));
    }
}
