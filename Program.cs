using System.ComponentModel.Design;
using System.IO.Compression;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Threading;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor;
using System.Text.Json;
using XmpCore.Impl.XPath;

namespace FileSystemEvents;

class Program
{


    static void Main()
    {
        Watch(".", "*");
    }

    static void Watch(string path, string filter) {
        using var watcher = new FileSystemWatcher(path, filter);
        watcher.Created += OnCreated;
        watcher.Error += OnError;
        watcher.IncludeSubdirectories = false;
        watcher.EnableRaisingEvents = true;
        Console.WriteLine(System.IO.Directory.GetCurrentDirectory());
        Console.WriteLine("Listening for events...");
        Console.ReadLine();
    }

    private static void OnCreated(object sender, FileSystemEventArgs e)
    {
        string ext = Path.GetExtension(e.FullPath).ToLower();

        switch (ext)
        {
            case ".jpg":
            case ".jpeg":
                Console.WriteLine("found img!");
                HandleImage(e.FullPath, System.IO.Directory.GetCurrentDirectory());
                break;
            case ".zip":
                Console.WriteLine("found zip!");
                ZipHandle(e.FullPath, System.IO.Directory.GetCurrentDirectory());
                break;
            default:
                break;
        }
    }

    private static async void HandleImage(string path, string curr_dir)
    {
        string name = Path.GetFileName(path);
        System.DateTime date = GetDate(path) ?? File.GetCreationTime(path);

        if (Path.GetFileNameWithoutExtension(path).Length != 8) {

        }
        else
        {

        }
        var (country, city) = await Convertt(GetGps(path).lat, GetGps(path).lon);
        if(country == null){
            string sub_no_location = Path.Combine(curr_dir, date.Year.ToString(), date.Month.ToString(), "Unknown");
            System.IO.Directory.CreateDirectory(sub_no_location);
            string path_no_loc= Path.Combine(sub_no_location, name);
            File.Move(path, path_no_loc);
            return;
        }
        string sub = Path.Combine(curr_dir, date.Year.ToString(), date.Month.ToString(), country);
        System.IO.Directory.CreateDirectory(sub);
        string new_path = Path.Combine(sub, name);
        File.Move (path, new_path);
    }



    private static void ZipHandle(string path, string curr_dir)
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "tmp");
        System.IO.Directory.CreateDirectory(tempRoot);


        string extractPath = Path.Combine(tempRoot, Path.GetFileNameWithoutExtension(path));

        if (System.IO.Directory.Exists(extractPath)) 
            System.IO.Directory.Delete(extractPath, true);

        ZipFile.ExtractToDirectory(path, extractPath);
        Console.WriteLine("start of extracting zip");
        int i = 1;
        foreach (var entry in System.IO.Directory.EnumerateFiles(extractPath, "*.*", SearchOption.AllDirectories))
        {
            Console.WriteLine($"\t{i} img in zip found");
            string ext = Path.GetExtension(entry).ToLowerInvariant();
            if (ext == ".jpg" || ext == ".jpeg")
                HandleImage(Path.GetFullPath(entry), curr_dir);
            i++;
        }
        File.Delete(path);
        Console.WriteLine("end of extracting😎😎😎😎");
    }

    private static void OnError(object sender, ErrorEventArgs e)
    {
        Console.WriteLine(e.GetException());
    }




    private static DateTime? GetDate(string filePath) {
        var directories = ImageMetadataReader.ReadMetadata(filePath);
        var subIfd = directories.OfType<ExifSubIfdDirectory>().FirstOrDefault();
        if (subIfd.TryGetDateTime(ExifDirectoryBase.TagDateTimeOriginal, out DateTime dt))
            return dt;

        return null;
    }



    public static (double? lat, double? lon) GetGps(string filePath)
    {
        var directories = ImageMetadataReader.ReadMetadata(filePath);
        var gps = directories.OfType<GpsDirectory>().FirstOrDefault();

        if (gps == null) return (null, null);

        var location = gps.GetGeoLocation();
        if (location == null) return (null, null);

        return (location.Latitude, location.Longitude);
    }



    private static async Task<(string? country, string? city)> Convertt(double? lat, double? lon){
        if (lat == null || lon == null)
        {
            return (null, null);
        }


        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MyProject/1.0");
        string latStr = lat.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string lonStr = lon.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Console.WriteLine($"https://nominatim.openstreetmap.org/reverse?lat={latStr}&lon={lonStr}&format=json");
        string url = $"https://nominatim.openstreetmap.org/reverse?lat={latStr}&lon={lonStr}&format=json";

        var json = await client.GetStringAsync(url);
        using var doc = JsonDocument.Parse(json);

        var address = doc.RootElement.GetProperty("address");

        string? country = address.TryGetProperty("country", out var c) ? c.GetString() : null;
        string? city =
            address.TryGetProperty("city", out var cc) ? cc.GetString() :
            address.TryGetProperty("town", out var t) ? t.GetString() :
            address.TryGetProperty("village", out var v) ? v.GetString() : null;

        return (country, city);
    }
}