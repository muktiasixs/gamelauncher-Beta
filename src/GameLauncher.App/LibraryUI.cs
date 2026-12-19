using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GameLauncher.App.ViewModels;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace GameLauncher.App.ViewModels {
    public record SiteFolder(string Domain, string Label, int Count);
    public record SavedLink(string Title, string Url)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public string Domain { get; } = SiteFor(Url);
        public static string SiteFor(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return "Other";
            var host = uri.IdnHost.ToLowerInvariant();
            if (host.EndsWith(".itch.io", StringComparison.Ordinal)) return "itch.io";
            return host.StartsWith("www.",StringComparison.Ordinal) ? host[4..] : host;
        }
        public static IEnumerable<string> Entries(string input)
        {
            foreach(var line in input.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
            {
                if(line.Contains('|')) { yield return line; continue; }
                foreach(var part in System.Text.RegularExpressions.Regex.Split(line,@"(?i)[,;]?\s+(?=https?://)"))
                    yield return part;
            }
        }
        public static SavedLink? Parse(string line)
        {
            var parts = line.Split('|',2,StringSplitOptions.TrimEntries);
            if (!Uri.TryCreate(parts[0],UriKind.Absolute,out var uri) ||
                uri.Scheme is not ("http" or "https") || uri.Host=="" || uri.UserInfo!="") return null;
            var slug=uri.Segments.LastOrDefault()?.Trim('/') ?? "";
            var title=slug.Length==0 || slug.All(char.IsDigit) ? uri.Host+uri.AbsolutePath.TrimEnd('/') :
                Uri.UnescapeDataString(slug).Replace('-', ' ').Replace('_',' ');
            return new(parts.Length==2 && parts[1]!="" ? parts[1] : title,uri.AbsoluteUri);
        }
    }
}

namespace GameLauncher.App {
public partial class MainWindow
{
    private string? wishlistFile;
    private List<SavedLink> savedLinks=new();
    private bool locked;
    private readonly DispatcherTimer resetStatus=new(){Interval=TimeSpan.FromSeconds(5)};
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
    private void SetupLibrary(MainWindowViewModel vm)
    {
        if (this.TryGetPlatformHandle() is {} handle){
            int color=0x212121, square=1;
            DwmSetWindowAttribute(handle.Handle,34,ref color,4);
            DwmSetWindowAttribute(handle.Handle,33,ref square,4);
        }
        PropertyChanged+=(_,e)=>{
            if(e.Property==WindowStateProperty) MaxButton.Content=WindowState==WindowState.Maximized?"\uE923":"\uE922";
        };
        void LoadSettings(GameLauncher.Core.Storage.LauncherPaths? paths)
        {
            var directory = paths?.DataDirectory;
            LoadAppearance(directory);
            wishlistFile = directory == null ? null : Path.Combine(directory, "wishlist.json");
            ClearIcons();
            index = null;
            removed.Clear(); UndoButton.IsEnabled=false; editing=null; EditAction.Content="Edit"; SaveLink.Content="+ Add";
            savedLinks = new();
            LinkInput.Text = "";
            locked = wishlistFile == null;
            LinkInfo.Text = locked ? "Choose a library with Set Folder first." : "";
            try {
                if (File.Exists(wishlistFile))
                    savedLinks = JsonSerializer.Deserialize<List<SavedLink>>(File.ReadAllText(wishlistFile)) ?? throw new JsonException();
            } catch(Exception){locked=true;LinkInfo.Text="Could not read your wishlist. Saving is disabled to protect the file.";}
            BuildFolders("");
            UpdateList();
        }
        vm.LibraryChanged += LoadSettings;
        LoadSettings(null);
        resetStatus.Tick+=(_,_)=>{resetStatus.Stop();UpdateList();};
        vm.PropertyChanged+=(_,e)=>{
            if(e.PropertyName==nameof(vm.IsWishlist)){
                if(!vm.IsWishlist) { fetching?.Cancel(); fetching=null; }
                if(!vm.IsArchives)ArchivePassword.Text="";
                Search.Watermark=vm.IsArchives?"Search archives":vm.IsWishlist?"Search titles or URLs":"Search games";
                resetStatus.Stop();
                if(!vm.IsWishlist) vm.Filter(Search.Text??"");
                UpdateList();
            }
            if(e.PropertyName==nameof(vm.Status) && !vm.IsWishlist){
                Footer.Text=vm.Status;
                resetStatus.Stop(); resetStatus.Start();
            }
        };
        vm.Games.CollectionChanged+=(_,_)=>UpdateCount(vm);
    }
    private GameLauncher.Core.Storage.GameSort order;
    private int filter;
    private void FilterClick(object? sender, RoutedEventArgs e){
        if(sender is MenuItem item && int.TryParse(item.Tag?.ToString(),out filter)){
            FilterButton.Content=new[]{"Filter ▾","Unplayed ▾","No image ▾","≥ 1 GB ▾"}[filter];
            (DataContext as MainWindowViewModel)?.SetView(order,filter);
        }
    }
    private void SortClick(object? sender, RoutedEventArgs e){
        if(sender is MenuItem item && Enum.TryParse(item.Tag?.ToString(),out order)){
            SortButton.Content=new[]{"A–Z ▾","Recent ▾","Largest ▾","Newest ▾"}[(int)order];
            (DataContext as MainWindowViewModel)?.SetView(order,filter);
        }
    }
    private void UpdateCount(MainWindowViewModel vm){
        if(vm.IsArchives || vm.IsWishlist)return;
        Total.Text=vm.Games.Count==1 ? "1 game" : $"{vm.Games.Count} games";
        if(!resetStatus.IsEnabled) Footer.Text=$"{vm.Store?.Games.Count ?? 0} games in library";
    }
    private bool loadingFolders;
    private string SelectedSite => (SiteList.SelectedItem as SiteFolder)?.Domain ?? "";
    private void BuildFolders(string selected)
    {
        loadingFolders=true;
        var sites=savedLinks.GroupBy(x=>x.Domain).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key)
            .Select(g=>new SiteFolder(g.Key,g.Key,g.Count())).ToList();
        sites.Insert(0,new SiteFolder("", "All sites", savedLinks.Count));
        SiteList.ItemsSource=sites;
        SiteList.SelectedItem=sites.Find(x=>x.Domain==selected) ?? sites[0];
        loadingFolders=false;
    }
    private void SiteChanged(object? sender, SelectionChangedEventArgs e)
    {
        if(!loadingFolders) UpdateList();
    }
    private void UpdateList(){
        if(DataContext is not MainWindowViewModel vm)return;
        if(vm.IsArchives){ReadArchives();return;}
        if(!vm.IsWishlist){UpdateCount(vm);return;}
        var q=Search.Text?.Trim()??"";
        var site=SelectedSite;
        if (index == null || indexedStore != vm.Store){
            indexedStore=vm.Store;
            index=WishIndex.Build(savedLinks,vm.Store?.Games ?? []);
            foreach(var row in index)row.SiteIcon=GetIcon(row.Url);
        }
        var selected=Active?.Link;
        var keys=q=="" ? null : index.Where(x=>x.Title.Contains(q,StringComparison.OrdinalIgnoreCase)||x.Url.Contains(q,StringComparison.OrdinalIgnoreCase)).Select(x=>x.Key).ToHashSet();
        var rows=index.Where(x=>(site==""||x.Link.Domain==site) && (keys==null||keys.Contains(x.Key)))
            .Where(x=>Mode.SelectedIndex switch {1=>x.Related,2=>x.Possible,_=>true}).ToList();
        if(WishSort.SelectedIndex==1) rows=rows.OrderBy(r=>r.Title,StringComparer.OrdinalIgnoreCase).ToList();
        if(WishSort.SelectedIndex==2 || Mode.SelectedIndex==1) rows=WishIndex.Grouped(rows);
        visibleRows=rows;
        bindingRows=true;
        Links.ItemsSource=rows;
        Links.SelectedItem=rows.Find(r=>ReferenceEquals(r.Link,selected))??(afterDelete>=0 ? rows.ElementAtOrDefault(Math.Min(afterDelete,rows.Count-1)) : null);
        afterDelete=-1;
        bindingRows=false;
        if(Links.SelectedItem is {} item) Links.ScrollIntoView(item); else if(rows.Count>0)Links.ScrollIntoView(rows[0]);
        ShowDetails();
        NoLinks.IsVisible=rows.Count==0;
        Total.Text=rows.Count==1 ? "1 link" : $"{rows.Count} links";
        Footer.Text=savedLinks.Count==1 ? "1 link in wishlist" : $"{savedLinks.Count} links in wishlist";
    }
    private bool SaveLinks(List<SavedLink> next){
        if(locked || wishlistFile == null)return false;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(wishlistFile)!);
            File.WriteAllText(wishlistFile+".tmp",JsonSerializer.Serialize(next));
            File.Move(wishlistFile+".tmp",wishlistFile,true);
            index=null; savedLinks=next;
            BuildFolders(SelectedSite);
            UpdateList();
            return true;
        } catch(Exception ex){LinkInfo.Text=ex.Message;return false;}
    }
    private void AddLinks(object? sender,RoutedEventArgs e){
        var next=savedLinks.ToList();
        if(editing!=null){
            var pos=next.FindIndex(x=>ReferenceEquals(x,editing));
            if(string.IsNullOrWhiteSpace(LinkInput.Text)){EndEdit();return;}
            var replacement=SavedLink.Parse(LinkInput.Text.Trim());
            if(pos<0 || replacement==null || LinkInput.Text.Trim().Contains('\n')){LinkInfo.Text="Enter one URL | title, or clear to cancel.";return;}
            next[pos]=replacement;
            if(SaveLinks(next)){EndEdit();LinkInfo.Text="Link updated.";}
            return;
        }
        var seen=next.Select(x=>x.Url).ToHashSet();
        int duplicate=0, invalid=0, before=next.Count;
        var rejected=new List<string>();
        foreach(var line in SavedLink.Entries(LinkInput.Text??"")){
            var link=SavedLink.Parse(line);
            if(link==null){invalid++;rejected.Add(line);}
            else if(seen.Add(link.Url))next.Add(link);
            else duplicate++;
        }
        if(next.Count>before)next=next.Skip(before).Concat(next.Take(before)).ToList();
        if(next.Count==before || SaveLinks(next)){
            if(next.Count>before && WishSort.SelectedIndex==0){
                Search.Text="";
                SiteList.SelectedIndex=0;
                Mode.SelectedIndex=0;
                Links.SelectedIndex=-1;
                UpdateList();
                Links.ScrollIntoView(0);
            }
            LinkInput.Text=string.Join(Environment.NewLine,rejected);
            LinkInfo.Text=$"{next.Count-before} saved · {duplicate} duplicates · {invalid} invalid";
        }
    }
    private void OpenLink(object? sender,RoutedEventArgs e){
        if(e is Avalonia.Input.TappedEventArgs tap && tap.GetPosition(Links).X >= Links.Bounds.Width - 22)return;
        if(Active?.Link is not SavedLink item || SavedLink.Parse(item.Url)?.Url != item.Url){LinkInfo.Text="Select a link first.";return;}
        try{Process.Start(new ProcessStartInfo(item.Url){UseShellExecute=true});}catch(Exception ex){LinkInfo.Text=ex.Message;}
    }

}
}
