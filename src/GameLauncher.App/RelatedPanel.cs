using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GameLauncher.App.ViewModels;
using System.Security.Cryptography;
using System.Text;

namespace GameLauncher.App;

public partial class MainWindow
{
    private readonly Dictionary<string,Bitmap?> icons=new();
    private void ClearIcons()
    {
        foreach(var icon in icons.Values)icon?.Dispose();
        icons.Clear();
    }
    private Bitmap? GetIcon(string url)
    {
        if(wishlistFile==null || !Uri.TryCreate(url,UriKind.Absolute,out var uri))return null;
        var host=uri.IdnHost.ToLowerInvariant();
        if(icons.TryGetValue(host,out var image))return image;
        var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(host))).ToLowerInvariant();
        var file=Path.Combine(Path.GetDirectoryName(wishlistFile)!,"site-icons",key+".png");
        try{if(File.Exists(file))image=new Bitmap(file);}catch(Exception){image=null;}
        return icons[host]=image;
    }

    private List<WishRow> companions=new();
    private ScrollViewer? listScroll;
    private string? lastPanel;
    private bool pending;
    private void UpdatePairs()
    {
        foreach(var row in companions)row.Mark(false);
        companions=Active is {Related:true} active && index!=null
            ? index.Where(row=>row.Key==active.Key && !ReferenceEquals(row,active)).ToList() : new();
        foreach(var row in companions)row.Mark(true);
        lastPanel=null;
        if(companions.Count==0){PairPanel.IsVisible=false;PairRows.Children.Clear();return;}
        QueuePairs();
    }
    private void QueuePairs()
    {
        if(pending)return;
        pending=true;
        Dispatcher.UIThread.Post(()=>{
            pending=false;
            if(companions.Count==0)return;
            if(listScroll==null){
                listScroll=Links.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
                if(listScroll!=null)listScroll.ScrollChanged+=(_,_)=>QueuePairs();
                Links.SizeChanged+=(_,_)=>QueuePairs();
            }
            var hidden=new List<(WishRow Row,string Position)>();
            foreach(var row in companions){
                var at=visibleRows.FindIndex(r=>ReferenceEquals(r,row));
                if(at<0){hidden.Add((row,"Filtered"));continue;}
                var container=Links.ContainerFromIndex(at);
                var y=container?.TranslatePoint(default,Links)?.Y;
                if(y is double top && top>=-1 && top+container!.Bounds.Height<=Links.Bounds.Height+1)continue;
                var first=Links.GetRealizedContainers().Select(c=>Links.IndexFromContainer(c)).DefaultIfEmpty(0).Min();
                var above=y.HasValue ? y.Value<0 : at<first;
                hidden.Add((row,(above ? "↑ " : "↓ ")+(at+1)));
            }
            var signature=string.Join(",",hidden.Select(h=>h.Position));
            if(signature==lastPanel)return;
            lastPanel=signature;
            PairRows.Children.Clear();
            PairPanel.IsVisible=hidden.Count>0;
            foreach(var (row,label) in hidden){
                var line=new Grid{ColumnDefinitions=new ColumnDefinitions("62,*,32"),Height=38};
                var pos=new TextBlock{Text=label,Foreground=Brushes.LightSkyBlue,VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center};
                var text=new StackPanel{Orientation=Avalonia.Layout.Orientation.Horizontal,Spacing=8};
                if(row.SiteIcon!=null)text.Children.Add(new Image{Source=row.SiteIcon,Width=24,Height=24});
                else text.Children.Add(new TextBlock{Text=row.Badge,Width=24,FontSize=10,VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center});
                var title=new TextBlock{Text=row.Title,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center};
                var content=new DockPanel();
                DockPanel.SetDock(text,Dock.Left);
                text.Margin=new Thickness(0,0,8,0);
                content.Children.Add(text);
                content.Children.Add(title);
                var jump=new Button{Content=content,Background=Brushes.Transparent,Padding=new Thickness(0),BorderThickness=new Thickness(0),HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch,HorizontalContentAlignment=Avalonia.Layout.HorizontalAlignment.Stretch};
                ToolTip.SetTip(jump,row.Url);
                jump.Click+=(_,_)=>{
                    if(!visibleRows.Any(r=>ReferenceEquals(r,row))){
                        SiteList.SelectedIndex=0;
                        Mode.SelectedIndex=0;
                    }
                    Links.SelectedItem=row;
                    Links.ScrollIntoView(row);
                };
                var remove=new Button{Content="×",FontSize=18,Width=30,Height=30,DataContext=row,Background=Brushes.Transparent,Padding=new Thickness(0),BorderThickness=new Thickness(0)};
                ToolTip.SetTip(remove,"Remove this related link");
                remove.Click+=DeleteRow;
                Grid.SetColumn(jump,1);Grid.SetColumn(remove,2);
                line.Children.Add(pos);line.Children.Add(jump);line.Children.Add(remove);
                PairRows.Children.Add(line);
            }
        },DispatcherPriority.Background);
    }
}
