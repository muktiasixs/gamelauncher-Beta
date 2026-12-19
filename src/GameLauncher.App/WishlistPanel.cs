using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;

using GameLauncher.App.Services;
using GameLauncher.App.ViewModels;
using GameLauncher.Core.Storage;
using System.Security.Cryptography;
using System.Text;

namespace GameLauncher.App;

public partial class MainWindow
{
    private LibraryStore? indexedStore;
    private List<WishRow>? index;
    private List<WishRow> visibleRows = new();
    private WishRow? Active => Links.SelectedItem as WishRow;
    private CancellationTokenSource? fetching;

    private bool bindingRows;
    private int afterDelete=-1;
    private SavedLink? editing;
    private readonly Stack<(int Position,SavedLink Item)> removed=new();
    private void StopOpen(object? sender,Avalonia.Input.TappedEventArgs e)=>e.Handled=true;
    private void DeleteRow(object? sender,RoutedEventArgs e)
    {
        e.Handled=true;
        if(sender is not Button {DataContext:WishRow row})return;
        var pos=savedLinks.FindIndex(x=>ReferenceEquals(x,row.Link));
        if(pos<0)return;
        var next=savedLinks.ToList();
        next.RemoveAt(pos);
        afterDelete=visibleRows.IndexOf(row);
        if(!SaveLinks(next))return;
        if(ReferenceEquals(editing,row.Link))EndEdit();
        removed.Push((pos,row.Link));
        UndoButton.IsEnabled=true;
        LinkInfo.Text="Removed one link.";
    }
    private void UndoDelete(object? sender,RoutedEventArgs e)
    {
        if(!removed.TryPeek(out var entry))return;
        var next=savedLinks.ToList();
        next.Insert(Math.Min(entry.Position,next.Count),entry.Item);
        if(!SaveLinks(next))return;
        removed.Pop();
        UndoButton.IsEnabled=removed.Count>0;
        LinkInfo.Text="Link restored.";
    }
    private void EditLink(object? sender,RoutedEventArgs e)
    {
        if(editing!=null){EndEdit();return;}
        if(Active is not {} row)return;
        editing=row.Link;
        LinkInput.Text=row.Url+" | "+row.Title;
        SaveLink.Content="Update";
        EditAction.Content="Cancel";
        LinkInput.Focus();
    }
    private void EndEdit(){ editing=null; LinkInput.Text=""; SaveLink.Content="+ Add"; EditAction.Content="Edit"; }
    private void GoToGame(object? sender,RoutedEventArgs e)
    {
        if(Active?.Candidate is not {} game || DataContext is not MainWindowViewModel vm)return;
        Search.Text="";
        pause.Stop();
        filter=0;
        FilterButton.Content="Filter ▾";
        vm.ShowAll();
        vm.SetView(order,0);
        vm.Filter("");
        vm.SelectedRow=vm.Games.FirstOrDefault(x=>x.Entry.Id==game.Id);
        if(vm.SelectedRow is {} target) Avalonia.Threading.Dispatcher.UIThread.Post(()=>GameList.ScrollIntoView(target));
    }
    private void AutoChanged(object? sender,RoutedEventArgs e)=>ShowDetails(true);
    private void WishChanged(object? sender, SelectionChangedEventArgs e)
    {
        if(!bindingRows && _initialized)ShowDetails(true);
    }
    private void ModeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_initialized && Links != null) UpdateList();
    }
    private void PickRandom(object? sender, RoutedEventArgs e)
    {
        var other=visibleRows.Where(x=>x.Key!=Active?.Key).DistinctBy(x=>x.Key).ToArray();
        if(other.Length==0) return;
        var row=other[Random.Shared.Next(other.Length)];
        Links.SelectedItem=row;
        Links.ScrollIntoView(row);
    }
    private string CoverFile(WishRow row) => Path.Combine(Path.GetDirectoryName(wishlistFile!)!,
        "wishlist-covers", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(row.Url)))+".png");

    private void ShowDetails(bool userSelected=false)
    {
        UpdatePairs();
        if(fetching!=null) LinkInfo.Text="";
        fetching?.Cancel();
        fetching=null;
        FetchCover.IsEnabled=Active!=null;
        var old=WishImage.Source as Bitmap;
        WishImage.Source=null;
        old?.Dispose();
        var row=Active;
        if(editing!=null && row?.Link!=editing)EndEdit();
        WishTitle.Text=row?.Title;
        GoGame.IsVisible=row?.Possible==true;
        MatchHint.IsVisible=row?.Possible==true;
        MatchHint.Text=row?.Candidate is {} game ? $"Possible match: {game.Title}" : "";

        SiteFallback.Source=row?.SiteIcon;
        SiteFallback.IsVisible=row?.HasIcon==true;
        CoverHint.Text=row==null ? "Select a link" : row.Link.Domain;
        if(row==null || wishlistFile==null)return;
        var file=CoverFile(row);
        if(File.Exists(file))try{
            using var input=File.OpenRead(file);
            WishImage.Source=new Bitmap(input);
            SiteFallback.IsVisible=false;
            CoverHint.Text="";
        }catch(Exception){CoverHint.Text="Preview unavailable. Try Reload.";}
        else if(userSelected && AutoPreview.IsChecked==true)FetchImage(null,new RoutedEventArgs());
    }
    private async void FetchImage(object? sender,RoutedEventArgs e)
    {
        if(Active is not {} row)return;
        using var request=new CancellationTokenSource(TimeSpan.FromSeconds(12));
        fetching=request;
        FetchCover.IsEnabled=false;
        LinkInfo.Text="Loading public preview…";
        try{
            if(sender==null)await Task.Delay(450,request.Token);
            var bytes=await WishPreview.Load(row.Url,request.Token);
            if(fetching!=request)return;
            using var stream=new MemoryStream(bytes);
            var image=Bitmap.DecodeToWidth(stream,400);
            (WishImage.Source as Bitmap)?.Dispose();
            WishImage.Source=image;
            SiteFallback.IsVisible=false;
            CoverHint.Text="";
            LinkInfo.Text="";
        }catch(Exception ex){
            if(fetching==request){
                var reason=WishPreview.Explain(ex);
                LinkInfo.Text=reason;
                if(WishImage.Source==null)CoverHint.Text=row.Link.Domain;
            }
        }finally{
            if(fetching==request){fetching=null;FetchCover.IsEnabled=true;}
        }
    }
}
