namespace FChat.Windows.Services;

/// <summary>Small file store for the session token, language and theme.</summary>
public sealed class AppStore
{
    private readonly string _path;
    private string _lang = "en";
    private bool _dark = true;
    private string? _token;
    private string? _email;
    private string? _displayName;
    private bool _foldersSeeded;

    public AppStore()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FChat");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "state.txt");
        try
        {
            if (!File.Exists(_path)) return;
            foreach (var line in File.ReadAllLines(_path))
            {
                var at = line.IndexOf('=');
                if (at <= 0) continue;
                var key = line[..at];
                var value = line[(at + 1)..];
                switch (key)
                {
                    case "lang":
                        _lang = value == "fa" ? "fa" : "en";
                        break;
                    case "dark":
                        _dark = value != "0";
                        break;
                    case "token":
                        _token = Empty(value);
                        break;
                    case "email":
                        _email = Empty(value);
                        break;
                    case "name":
                        _displayName = Empty(value);
                        break;
                    case "foldersSeeded":
                        _foldersSeeded = value == "1";
                        break;
                }
            }
        }
        catch
        {
            // A broken state file must never stop the app from opening.
        }
    }

    public string Lang
    {
        get => _lang;
        set
        {
            _lang = value;
            Save();
        }
    }

    public bool Dark
    {
        get => _dark;
        set
        {
            _dark = value;
            Save();
        }
    }

    public string? Token
    {
        get => _token;
        set
        {
            _token = value;
            Save();
        }
    }

    public string? Email
    {
        get => _email;
        set
        {
            _email = value;
            Save();
        }
    }

    public string? DisplayName
    {
        get => _displayName;
        set
        {
            _displayName = value;
            Save();
        }
    }

    public bool FoldersSeeded
    {
        get => _foldersSeeded;
        set
        {
            _foldersSeeded = value;
            Save();
        }
    }

    public void ClearSession()
    {
        _token = null;
        _email = null;
        _displayName = null;
        _foldersSeeded = false;
        Save();
    }

    private static string? Empty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private void Save()
    {
        try
        {
            var lines = new[]
            {
                "lang=" + _lang,
                "dark=" + (_dark ? "1" : "0"),
                "token=" + (_token ?? ""),
                "email=" + (_email ?? ""),
                "name=" + (_displayName ?? ""),
                "foldersSeeded=" + (_foldersSeeded ? "1" : "0"),
            };
            File.WriteAllLines(_path, lines);
        }
        catch
        {
            // Ignore disk errors. The session still works for this run.
        }
    }
}
