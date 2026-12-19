using System.Net;
using System.Text.RegularExpressions;

namespace GameLauncher.App.Services;

public static class WishPreview
{
    private static readonly HttpClient Client = new(new HttpClientHandler {
        UseCookies=false,AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.All
    });
    static WishPreview()
    {
        Client.DefaultRequestHeaders.UserAgent.ParseAdd("Eksora/1.1");
    }
    public static string Explain(Exception ex) => ex switch {
        HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError } =>
            "Certificate check failed. Use Open to view the site.",
        HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized } =>
            "This site restricts access. Use Open.",
        HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } => "Site busy. Try again later.",
        HttpRequestException { StatusCode: {} code } => $"Site returned HTTP {(int)code}.",
        HttpRequestException => "Could not connect to this site.",
        OperationCanceledException => "Preview timed out. Try Reload.",
        InvalidDataException => "No supported public image. Use Open.",
        _ => "Could not display this image."
    };
    private static readonly string[] Sites = ["ryuugames.com","dlsite.com","itch.io","itch.zone","steampowered.com",
        "steamstatic.com","steamcommunity.com","f95zone.to","f95zone.to.it","kimochi.info","otomi-games.com",
        "ero-labs.com","cup2d.com","hentakugames.com","repack-games.com","adult-doujin-game.com","steamusercontent.com"];
    public static bool Allowed(Uri uri) => uri.Scheme=="https" && uri.IsDefaultPort && uri.UserInfo=="" &&
        Sites.Any(s=>uri.IdnHost==s || uri.IdnHost.EndsWith("."+s,StringComparison.OrdinalIgnoreCase));

    public static Uri? FindImage(string html,Uri page)
    {
        foreach(Match tag in Regex.Matches(html,@"<meta\s[^>]{1,4096}>",RegexOptions.IgnoreCase)){
            var attrs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(Match a in Regex.Matches(tag.Value,"""(property|name|content)\s*=\s*["']([^"']*)["']""",RegexOptions.IgnoreCase))
                attrs[a.Groups[1].Value]=a.Groups[2].Value;
            if(attrs.Values.Any(x=>x.ToLowerInvariant() is "og:image" or "twitter:image" or "og:image:secure_url" or "twitter:image:src" or "og:image:url")
               && attrs.TryGetValue("content",out var src) && Uri.TryCreate(page,WebUtility.HtmlDecode(src),out var image)
               && Allowed(image))return image;
        }
        return null;
    }
    private static async Task<(byte[] Bytes, Uri Final)> Read(Uri uri,bool image,CancellationToken ct){
        for(int i=0;i<4 && Allowed(uri);i++){
            using var response=await Client.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct);
            if((int)response.StatusCode is >=300 and <400 && response.Headers.Location is {} next){
                uri=new Uri(uri,next); continue;
            }
            response.EnsureSuccessStatusCode();
            var type=response.Content.Headers.ContentType?.MediaType;
            if(image ? type is not ("image/jpeg" or "image/png" or "image/webp") : type!="text/html")break;
            var limit=image ? 6000000 : 1200000;
            using var output=new MemoryStream();
            await using var stream=await response.Content.ReadAsStreamAsync(ct);
            var buffer=new byte[16384];
            while(output.Length<limit){
                var n=await stream.ReadAsync(buffer,ct);
                if(n==0)return(output.ToArray(),uri);
                output.Write(buffer,0,n);
            }
            if(!image)return(output.ToArray(),uri);
            break;
        }
        throw new InvalidDataException();
    }
    public static async Task<byte[]> Load(string url,CancellationToken ct){
        var uri=new Uri(url);
        if(Allowed(uri) && uri.Host=="store.steampowered.com" && Regex.Match(uri.AbsolutePath,@"^/app/([0-9]+)(?:/|$)") is {Success:true} app){
            var header=new Uri($"https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/{app.Groups[1].Value}/header.jpg");
            try{return (await Read(header,true,ct)).Bytes;}
            catch(Exception ex) when(ex is HttpRequestException or InvalidDataException){}
        }
        var page=await Read(uri,false,ct);
        var src=FindImage(System.Text.Encoding.UTF8.GetString(page.Bytes),page.Final) ?? throw new InvalidDataException();
        return (await Read(src,true,ct)).Bytes;
    }
}
