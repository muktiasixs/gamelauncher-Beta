using System.Text.RegularExpressions;
using GameLauncher.Core.Models;

namespace GameLauncher.App.ViewModels;

public sealed record WishRow(SavedLink Link,string Key,string Code,GameEntry? Candidate,int Count) : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public Avalonia.Media.Imaging.Bitmap? SiteIcon { get; set; }
    public bool HasIcon => SiteIcon != null;
    private static readonly Avalonia.Media.IBrush RelatedBrush=Avalonia.Media.Brush.Parse("#234560");
    public Avalonia.Media.IBrush? Highlight {get;private set;}
    public void Mark(bool match)
    {
        Highlight=match ? RelatedBrush : null;
        PropertyChanged?.Invoke(this,new(nameof(Highlight)));
    }
    public string Badge => Link.Domain switch {
        "ryuugames.com"=>"RY", "dlsite.com"=>"DL", "ci-en.dlsite.com"=>"CI", "itch.io"=>"IT",
        "f95zone.to"=>"F95", "f95zone.to.it"=>"F95i", "store.steampowered.com"=>"ST",
        _=>Link.Domain[..Math.Min(2,Link.Domain.Length)].ToUpperInvariant()
    };
    public Avalonia.Media.IBrush BadgeColor => Link.Domain switch {
        "ryuugames.com"=>Avalonia.Media.Brushes.DarkSlateBlue,
        "dlsite.com"=>Avalonia.Media.Brushes.SteelBlue,
        "itch.io"=>Avalonia.Media.Brushes.Firebrick,
        _=>Avalonia.Media.Brushes.DarkSlateGray
    };
    public string Title => Link.Title;
    public string Url => Link.Url;
    public bool Possible => Candidate != null;
    public bool Related => Count > 1;
    public string GroupLabel => $"{Count} links";
    public string Subtitle => Link.Domain + (Code.Length>0 ? "   ·   "+Code : "");
}

public static class WishIndex
{
    private static readonly Regex Product = new("RJ[0-9]{6,}", RegexOptions.IgnoreCase|RegexOptions.Compiled);
    private static readonly Regex Noise = new(@"\[[^\]]{0,60}\]|\b(?:win(?:dows)?|english|uncensored|cracked|eng|steam|v(?:er(?:sion)?)?\.?\s*\d[\d.]*[a-z]?)\b|\s+[|｜]\s+.*$",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    private static readonly Regex Separators = new(@"[^\p{L}\p{Nd}]",RegexOptions.Compiled);
    private static string Normalize(string s) => Separators.Replace(Noise.Replace(Product.Replace(s,""),""),"").ToUpperInvariant();
    private static string Code(string text)
    {
        var ids=Product.Matches(text).Select(m=>m.Value.ToUpperInvariant()).Distinct().Take(2).ToArray();
        return ids.Length==1 ? ids[0] : "";
    }
    public static List<WishRow> Grouped(IEnumerable<WishRow> rows) =>
        rows.GroupBy(r=>r.Key).OrderByDescending(g=>g.Count()>1).SelectMany(g=>g).ToList();

    public static List<WishRow> Build(IEnumerable<SavedLink> source,IEnumerable<GameEntry> library)
    {
        var games=library.Select(g=>(Game:g,Name:Normalize(g.Title),Id:Code(g.RelativePath+" "+g.Title))).ToList();
        var items=source.Select(x=>(Link:x,Name:Normalize(x.Title),Id:Code(x.Title+" "+x.Url))).ToList();
        var hints=items.Where(x=>x.Id!="" && x.Name.Length>=5).GroupBy(x=>x.Name)
            .ToDictionary(g=>g.Key,g=>g.Select(x=>x.Id).Distinct().ToArray());
        var rows=items.Select(x=>{
            var key=x.Id!="" ? x.Id : hints.TryGetValue(x.Name,out var ids) && ids.Length==1 ? ids[0]
                : x.Name.Length>=5 ? "name:"+x.Name : "url:"+x.Link.Url;
            var candidate=games.FirstOrDefault(g=>g.Id!="" && g.Id==x.Id).Game;
            candidate ??= games.FirstOrDefault(g=>(g.Id==""||x.Id==""||x.Id==g.Id) &&
                (g.Name.Length>=4 && g.Name==x.Name || g.Name.Length>=8 && x.Name.StartsWith(g.Name,StringComparison.Ordinal))).Game;
            return new WishRow(x.Link,key,x.Id,candidate,1);
        });
        var list=rows.ToList();
        var counts=list.GroupBy(r=>r.Key).ToDictionary(g=>g.Key,g=>g.Count());
        return list.Select(r=>r with {Count=counts[r.Key]}).ToList();
    }
}
