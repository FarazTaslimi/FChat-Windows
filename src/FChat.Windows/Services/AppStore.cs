using System.Text.Json;

namespace FChat.Windows.Services;

public sealed class StoredAccount
{
    public string Token { get; set; } = "";
    public string Email { get; set; } = "";
    public string? DisplayName { get; set; }
}

/// <summary>Small file store for the session, saved accounts, language and theme.</summary>
public sealed class AppStore
{
    private readonly string _path;
    private string _lang = "en";
    private bool _dark = true;
    private string? _token;
    private string? _email;
    private string? _displayName;
    private bool _foldersSeeded;
    private readonly List<StoredAccount> _accounts = new();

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
                    case "accounts":
                        try
                        {
                            var parsed = JsonSerializer.Deserialize<List<StoredAccount>>(value);
                            if (parsed != null)
                            {
                                _accounts.Clear();
                                _accounts.AddRange(parsed.Where(a => !string.IsNullOrWhiteSpace(a.Token) || !string.IsNullOrWhiteSpace(a.Email)));
                            }
                        }
                        catch
                        {
                            // Ignore a broken accounts line.
                        }
                        break;
                }
            }
            if (!string.IsNullOrWhiteSpace(_token) && !string.IsNullOrWhiteSpace(_email) &&
                !_accounts.Any(a => a.Email.Equals(_email, StringComparison.OrdinalIgnoreCase)))
            {
                _accounts.Add(new StoredAccount { Token = _token!, Email = _email!, DisplayName = _displayName });
            }
        }
        catch
        {
            // A broken state file must never stop the app from opening.
        }
    }

    public IReadOnlyList<StoredAccount> Accounts => _accounts;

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

    public void AddAccount(string token, string email, string? displayName)
    {
        var cleanEmail = email.Trim();
        var cleanName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        var index = _accounts.FindIndex(a =>
            (!string.IsNullOrEmpty(cleanEmail) && a.Email.Equals(cleanEmail, StringComparison.OrdinalIgnoreCase)) ||
            a.Token == token);
        var account = new StoredAccount { Token = token, Email = cleanEmail, DisplayName = cleanName };
        if (index >= 0) _accounts[index] = account;
        else _accounts.Add(account);
        _token = token;
        _email = string.IsNullOrEmpty(cleanEmail) ? null : cleanEmail;
        _displayName = cleanName;
        Save();
    }

    public bool SwitchAccount(string email)
    {
        var saved = _accounts.FirstOrDefault(a => a.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        if (saved == null || string.IsNullOrWhiteSpace(saved.Token)) return false;
        _token = saved.Token;
        _email = string.IsNullOrEmpty(saved.Email) ? null : saved.Email;
        _displayName = saved.DisplayName;
        Save();
        return true;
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
                "accounts=" + JsonSerializer.Serialize(_accounts),
            };
            File.WriteAllLines(_path, lines);
        }
        catch
        {
            // Ignore disk errors. The session still works for this run.
        }
    }
}
