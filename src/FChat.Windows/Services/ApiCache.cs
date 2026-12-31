using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace FChat.Windows.Services;

/// <summary>Saves every successful GET response in app data and serves it when offline.</summary>
internal static class ApiCache
{
    public static bool UsedCache { get; private set; }

    public static void BeginFetch() => UsedCache = false;

    public static void MarkUsed() => UsedCache = true;

    public static bool IsOnline()
    {
        try
        {
            return NetworkInterface.GetIsNetworkAvailable();
        }
        catch
        {
            return true;
        }
    }

    public static string? Read(string? token, string path)
    {
        try
        {
            var file = FileFor(token, path);
            if (file == null || !File.Exists(file)) return null;
            var text = File.ReadAllText(file);
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch
        {
            return null;
        }
    }

    public static void Write(string? token, string path, string text)
    {
        try
        {
            var file = FileFor(token, path);
            if (file == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }
        catch
        {
            // A cache write error must not break network calls.
        }
    }

    private static string? FileFor(string? token, string path)
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FChat",
            "cache");
        var account = "acc_" + Key(token ?? "guest")[..16];
        var name = "r_" + Key(path)[..20] + ".json";
        return Path.Combine(root, account, name);
    }

    private static string Key(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash);
    }
}
