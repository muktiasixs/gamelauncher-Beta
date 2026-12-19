namespace GameLauncher.Platform.Windows;
public static class PaperTone
{
    public static double Measure(string path)
    {
        using var source = new Bitmap(path);
        using var sample = new Bitmap(source,32,32);
        double sum=0;
        for(int y=0;y<32;y++)
        for(int x=0;x<32;x++){
            var c=sample.GetPixel(x,y);
            sum+=(.213*c.R+.715*c.G+.072*c.B)*c.A/255;
        }
        return sum/1024;
    }
}
