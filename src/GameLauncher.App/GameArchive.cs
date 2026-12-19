using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using GameLauncher.App.ViewModels;
using SharpCompress.Archives;
using SharpCompress.Readers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GameLauncher.App;

public partial class MainWindow
{
    private sealed record Package(string FileName)
    {
        public override string ToString()=>Path.GetFileName(FileName);
    }
    private bool extracting;
    private void ReadArchives()
    {
        if(extracting || DataContext is not MainWindowViewModel { IsArchives:true } vm)return;
        var selected=(ArchiveList.SelectedItem as Package)?.FileName;
        try{
            var items=vm.Store==null ? Array.Empty<Package>() : Directory.EnumerateFiles(vm.Store.Paths.LibraryRoot)
                .Where(f=>Path.GetExtension(f).ToLowerInvariant() is ".zip" or ".rar" or ".7z")
                .Where(f=>Path.GetFileName(f).Contains(Search.Text?.Trim()??"",StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(File.GetLastWriteTimeUtc).Select(f=>new Package(f)).ToArray();
            ArchiveList.ItemsSource=items;
            ArchiveList.SelectedItem=items.FirstOrDefault(p=>p.FileName==selected);
            Total.Text=items.Length+" archives";
            Footer.Text=items.Length+" archives in view";
            ArchiveEmpty.IsVisible=items.Length==0;
            SelectArchive();
        }catch(Exception){ArchiveStatus.Text="Could not read the library folder.";}
    }
    private void ArchiveChanged(object? sender,SelectionChangedEventArgs e)=>SelectArchive();
    private void SelectArchive()
    {
        if(ArchiveStatus==null||extracting)return;
        ArchivePassword.Text="";
        ArchiveSource.Text="";
        RememberArchive.IsChecked=false;
        ArchiveDestination.Text="";
        UnpackButton.IsEnabled=false;
        ArchiveStatus.Text="Select an archive to review it.";
        if(ArchiveList.SelectedItem is not Package p || DataContext is not MainWindowViewModel {Store:{} store})return;
        try{
            var target=Path.Combine(store.Paths.LibraryRoot,Path.GetFileNameWithoutExtension(p.FileName));
            ArchiveDestination.Text=$"{Path.GetFileName(p.FileName)} · {new FileInfo(p.FileName).Length/1048576d:N1} MiB\n\nExtract to\n{target}";
            ArchiveSource.Text=ArchiveVault.Detect(p.FileName);
            UnpackButton.IsEnabled=!Directory.Exists(target)&&!File.Exists(target);
            ArchiveStatus.Text=UnpackButton.IsEnabled?"The original archive will be kept.":"Destination already exists.";
        }catch(Exception){ArchiveStatus.Text="File unavailable. Refresh the list.";}
    }
    private void SourceChanged(object? sender,TextChangedEventArgs e){
        if(StoredHint==null)return;
        var exists=ArchiveVault.Has(ArchiveSource.Text);
        StoredHint.Text=exists?"Saved password will be used if needed.":"Enter a password only if required.";
        ForgetArchive.IsEnabled=exists;
    }
    private void ForgetPassword(object? sender,RoutedEventArgs e){
        try{ArchiveVault.Forget(ArchiveSource.Text);ArchivePassword.Text="";ForgetArchive.IsEnabled=false;StoredHint.Text="Saved password removed.";}
        catch(Exception){StoredHint.Text="Unable to remove saved password.";}
    }
    private async void PickArchive(object? sender,RoutedEventArgs e){
        var files=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
            Title="Choose archive for review",
            FileTypeFilter=[new FilePickerFileType("Game archives"){Patterns=["*.zip","*.rar","*.7z"]}]});
        if(files.Count!=1||files[0].TryGetLocalPath() is not {} file)return;
        var items=ArchiveList.ItemsSource?.Cast<Package>().ToList()??new();
        var item=items.Find(x=>x.FileName==file)??new Package(file);
        if(!items.Contains(item))items.Insert(0,item);
        ArchiveList.ItemsSource=items;ArchiveList.SelectedItem=item;
        ArchiveList.ScrollIntoView(item);
        ArchiveEmpty.IsVisible=false;
    }
    private async void Unpack(object? sender,RoutedEventArgs e)
    {
        if(extracting || DataContext is not MainWindowViewModel {Store:{} store} vm || ArchiveList.SelectedItem is not Package p)return;
        var key=ArchiveSource.Text;
        var typed=ArchivePassword.Text;
        var save=RememberArchive.IsChecked==true&&!string.IsNullOrEmpty(typed);
        if(save&&string.IsNullOrWhiteSpace(key)){ArchiveStatus.Text="Enter a source name to remember the password.";return;}
        extracting=true;
        ArchiveControls.IsEnabled=ArchiveList.IsEnabled=BrowseArchive.IsEnabled=FolderPicker.IsEnabled=RefreshLibrary.IsEnabled=UnpackButton.IsEnabled=false;
        try{
            var secret=string.IsNullOrEmpty(typed)?ArchiveVault.Read(key):typed;
            ArchivePassword.Text="";
            ArchiveStatus.Text="Unpacking…";
            var progress=new Progress<int>(n=>{if(extracting)UnpackButton.Content=$"{n}%";});
            bool encrypted=false;
            var folder=await Task.Run(()=>GameArchive.Extract(p.FileName,store.Paths.LibraryRoot,progress,secret,()=>encrypted=true));
            var message="Unpacked "+Path.GetFileName(folder);
            if(save&&encrypted){
                try{ArchiveVault.Save(key!,secret!);message+=" · Password saved";ForgetArchive.IsEnabled=true;StoredHint.Text="Password saved for this Windows user.";}
                catch(Exception){message+=" · Could not save password";}
            }
            await vm.RefreshLibraryAsync();
            ArchiveStatus.Text=message;
        }
        catch(Exception ex){ArchiveStatus.Text=ex is IOException or InvalidDataException ? ex.Message : "Cannot unpack. Check password, format and integrity.";}
        finally{
            extracting=false;
            UnpackButton.Content="Unpack";
            ArchiveControls.IsEnabled=ArchiveList.IsEnabled=BrowseArchive.IsEnabled=FolderPicker.IsEnabled=RefreshLibrary.IsEnabled=true;
            UnpackButton.IsEnabled=!Directory.Exists(Path.Combine(store.Paths.LibraryRoot,Path.GetFileNameWithoutExtension(p.FileName)));
        }
    }
}

internal static class ArchiveVault
{
    private static string FileFor(string name)=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GameLauncher","ArchiveKeys",
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name.Trim().ToLowerInvariant())))+".dat");
    public static string Detect(string file){
        try{
            var lines=File.ReadLines(file+":Zone.Identifier").Take(25).ToArray();
            foreach(var tag in new[]{"ReferrerUrl=","HostUrl="}){
                var value=lines.FirstOrDefault(x=>x.StartsWith(tag,StringComparison.OrdinalIgnoreCase));
                if(value!=null&&Uri.TryCreate(value[tag.Length..],UriKind.Absolute,out var uri)&&uri.Scheme is "https" or "http")
                    return Regex.Replace(uri.IdnHost,"^www\\.","");
            }
        }catch(Exception){}
        var match=Regex.Match(Path.GetFileName(file),@"(?i)(?:^|[\[ (])(?:www\.)?([a-z0-9.-]+\.(?:com|net|io|to|info|org))(?=[\] )_-])");
        return match.Success?match.Groups[1].Value.ToLowerInvariant():"";
    }
    public static bool Has(string? name)=>!string.IsNullOrWhiteSpace(name)&&File.Exists(FileFor(name));
    public static string? Read(string? name)=>Has(name)?Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileFor(name!)),null,DataProtectionScope.CurrentUser)):null;
    public static void Forget(string? name){if(Has(name))File.Delete(FileFor(name!));}
    public static void Save(string name,string password){
        var path=FileFor(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path,ProtectedData.Protect(Encoding.UTF8.GetBytes(password),null,DataProtectionScope.CurrentUser));
    }
}

internal static class GameArchive
{
    internal static string Extract(string file,string library,IProgress<int>? progress=null,string? password=null,Action? encrypted=null)
    {
        string name=Path.GetFileNameWithoutExtension(file);
        if(string.IsNullOrWhiteSpace(name)||name.EndsWith('.')||name.EndsWith(' ')||
           name.Equals("mygamelauncher",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Rename this archive first.");
        var target=Path.Combine(library,name);
        if(Directory.Exists(target)||File.Exists(target))throw new IOException("Folder already exists.");
        using var archive=ArchiveFactory.OpenArchive(file,new ReaderOptions {Password=password});
        var entries=archive.Entries.Take(100001).ToList();
        if(entries.Count>100000 || !entries.Any(e=>!e.IsDirectory))throw new InvalidDataException("Invalid file count.");
        long remaining=128L<<30;
        long total=0;
        foreach(var entry in entries){
            if(entry.IsEncrypted){
                if(string.IsNullOrEmpty(password))throw new InvalidDataException("Password required for this archive.");
                encrypted?.Invoke();
            }
            if(entry.LinkTarget!=null || entry.Size<0 || entry.Size>remaining)
                throw new InvalidDataException("Link or size limit.");
            remaining-=entry.Size;
            total+=entry.Size;
        }
        var data=Directory.CreateDirectory(Path.Combine(library,"mygamelauncher"));
        if(data.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Invalid staging directory.");
        var stage=Path.Combine(data.FullName,"unpack-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try{
            long done=0;
            int last=-1;
            var buffer=new byte[131072];
            foreach(var entry in entries){
                var parts=(entry.Key??"").Replace('\\','/').TrimEnd('/').Split('/');
                if(parts.Any(p=>p.Length==0 || p.EndsWith('.') || p.EndsWith(' ') ||
                    p.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                    System.Text.RegularExpressions.Regex.IsMatch(p,@"(?i)^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)")))
                    throw new InvalidDataException("Unsafe archive path.");
                var dest=Path.GetFullPath(Path.Combine(stage,string.Join(Path.DirectorySeparatorChar,parts)));
                if(!dest.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unsafe archive path.");
                if(entry.IsDirectory){Directory.CreateDirectory(dest);continue;}
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                using var input=entry.OpenEntryStream();
                using var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                long left=entry.Size;
                int n;
                while((n=input.Read(buffer))!=0){
                    if(n>left)throw new InvalidDataException("Invalid entry size.");
                    output.Write(buffer,0,n);
                    done+=n;left-=n;
                    var percent=(int)(done*100/Math.Max(total,1));
                    if(percent!=last){progress?.Report(percent);last=percent;}
                }
                if(left!=0)throw new InvalidDataException("Incomplete file.");
            }
            Directory.Move(stage,target);
            return target;
        }
        finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
}
