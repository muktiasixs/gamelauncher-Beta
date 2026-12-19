using GameLauncher.App.ViewModels;
namespace GameLauncher.App.Tests;

public class WishlistTests
{
    [Theory]
    [InlineData("https://example.itch.io/demo","itch.io")]
    [InlineData("https://www.example.org/path","example.org")]
    [InlineData("https://sub.example.org/path","sub.example.org")]
    public void Folders_use_site_host(string url,string expected) =>
        Assert.Equal(expected, SavedLink.SiteFor(url));

    [Fact]
    public void Import_order_and_grouped_view_preserve_links_and_separate_conflicting_ids()
    {
        SavedLink[] links=[new("Moon Valley", "https://a.test/RJ123456"),new("Moon Valley","https://b.test/RJ333333"),
            new("Other language","https://c.test/RJ123456"),new("Different","https://c.test/2")];
        var rows=WishIndex.Build(links,[]);
        Assert.Equal(4,rows.Count);
        Assert.Equal(2,rows[0].Count);
        Assert.Equal(links,rows.Select(x=>x.Link).ToArray());
        Assert.NotEqual(rows[0].Key,rows[1].Key);
        var grouped=WishIndex.Grouped(rows);
        Assert.Equal(grouped[0].Key,grouped[1].Key);
        Assert.Equal(4,grouped.Count);
        Assert.Equal(4,rows.Select(x=>x.Url).Distinct().Count());
    }
    [Fact]
    public void Similar_title_produces_candidate_not_confirmed_ownership()
    {
        var game=new GameLauncher.Core.Models.GameEntry("a","test","test","Moon Valley v1.1",null,false,DateTimeOffset.Now,null,1);
        var rows=WishIndex.Build([new("Moon Valley [ENG]","https://example.org")],[game]);
        Assert.Equal(game,rows.Single().Candidate);
    }
    [Fact]
    public void Preview_parses_relative_metadata_but_rejects_untrusted_hosts()
    {
        var page=new Uri("https://demo.itch.io/game");
        Assert.Equal("https://demo.itch.io/art.jpg",GameLauncher.App.Services.WishPreview.FindImage("<meta content='/art.jpg' property='og:image'>",page)?.AbsoluteUri);
        Assert.Null(GameLauncher.App.Services.WishPreview.FindImage("<meta name='twitter:image' content='https://127.0.0.1/file'>",page));
        Assert.False(GameLauncher.App.Services.WishPreview.Allowed(new Uri("https://itch.io.other.test/a")));
    }
    [Fact]
    public void ParsesOneTabTitleAndNormalizesHost(){
        var link=SavedLink.Parse("https://EXAMPLE.org/game | Test");
        Assert.Equal("Test",link?.Title);
        Assert.Equal(SavedLink.Parse("https://example.org/game")?.Url,link?.Url);
    }
    [Theory]
    [InlineData("file:///C:/test.exe")]
    [InlineData("javascript:alert(1)")]
    [InlineData("invalid")]
    public void RejectsNonWebLinks(string input)=>Assert.Null(SavedLink.Parse(input));
    [Fact]
    public void PastePreservesOrderAndOneTabTitles()
    {
        var rows=SavedLink.Entries("https://a.test/my-game https://b.test/2\r\nhttps://c.test | Title with https://example.org").Select(SavedLink.Parse).ToList();
        Assert.Equal(3,rows.Count);
        Assert.Equal("my game",rows[0]?.Title);
        Assert.Equal("b.test/2",rows[1]?.Title);
        Assert.Equal("Title with https://example.org",rows[2]?.Title);
    }
}
