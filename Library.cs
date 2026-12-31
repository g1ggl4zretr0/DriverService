using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

// Библиотека картинок рулей: файлы называются VID_PID.png
static class Library
{
    // замените USERNAME на свой логин GitHub
    const string Url = "https://raw.githubusercontent.com/g1ggl4zretr0/DriverService/main/wheels/";

    static readonly HttpClient Http = new HttpClient();
    static readonly HashSet<string> Tried = new();
    static readonly string Cache = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriverService", "wheels");

    public static string Find(int vid, int pid)
    {
        var name = $"{vid:X4}_{pid:X4}.png";
        var cached = Path.Combine(Cache, name); // скачанная свежее встроенной
        if (File.Exists(cached)) return cached;
        var builtIn = Path.Combine(AppContext.BaseDirectory, "images", "wheels", name);
        return File.Exists(builtIn) ? builtIn : null;
    }

    public static async Task<bool> DownloadAsync(int vid, int pid)
    {
        var name = $"{vid:X4}_{pid:X4}.png";
        if (Find(vid, pid) != null || !Tried.Add(name)) return false;
        try
        {
            var data = await Http.GetByteArrayAsync(Url + name);
            Directory.CreateDirectory(Cache);
            await File.WriteAllBytesAsync(Path.Combine(Cache, name), data);
            return true;
        }
        catch (Exception) { return false; } // нет сети или такой модели пока нет
    }
}
