using System.Text.Json;

namespace FChat.Windows.Services;

public sealed class ChatPeer
{
    public string Id { get; set; } = "";
    public string? DisplayName { get; set; }
    public string? Username { get; set; }
    public long? LastSeenAt { get; set; }
    public long? LastReadAt { get; set; }
    public string? AvatarUrl { get; set; }
}

public sealed class ChatItem
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "direct";
    public string Name { get; set; } = "";
    public string? Visibility { get; set; }
    public string OwnerId { get; set; } = "";
    public bool IsOwner { get; set; }
    public string Role { get; set; } = "member";
    public int MemberCount { get; set; }
    public string? LastMessage { get; set; }
    public string? LastMessageKind { get; set; }
    public long? LastMessageAt { get; set; }
    public long UpdatedAt { get; set; }
    public int UnreadCount { get; set; }
    public bool Muted { get; set; }
    public bool Archived { get; set; }
    public bool Pinned { get; set; }
    public long? PinnedAt { get; set; }
    public ChatPeer? Peer { get; set; }
    public string? AvatarUrl { get; set; }
}

public sealed class StoryMedia
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "photo";
    public string? Url { get; set; }
    public bool Expired { get; set; }
}

public sealed class StorySlideItem
{
    public StoryMedia? Media { get; set; }
    public string Kind { get; set; } = "photo";
    public string Caption { get; set; } = "";
}

public sealed class ChatStory
{
    public string Id { get; set; } = "";
    public string UserId { get; set; } = "";
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public string Caption { get; set; } = "";
    public string Kind { get; set; } = "photo";
    public List<StorySlideItem> Items { get; set; } = new();
    public long CreatedAt { get; set; }
    public bool Viewed { get; set; }
    public bool Mine { get; set; }
}

public sealed class FolderRule
{
    public string? Kind { get; set; }
    public bool? Unread { get; set; }
    public bool? Muted { get; set; }
    public bool? Contacts { get; set; }
}

public sealed class ChatFolder
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Icon { get; set; }
    public FolderRule? IncludeRule { get; set; }
    public int Position { get; set; }
}

internal static class J
{
    public static string? Str(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return null;
        if (v.ValueKind != JsonValueKind.String) return null;
        var s = v.GetString();
        return string.IsNullOrWhiteSpace(s) || s == "null" ? null : s;
    }

    public static string Str0(JsonElement e, string name, string fallback = "")
        => Str(e, name) ?? fallback;

    public static bool Bool(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return false;
        return v.ValueKind == JsonValueKind.True || (v.ValueKind == JsonValueKind.False && v.GetBoolean());
    }

    public static bool? BoolN(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.True) return true;
        if (v.ValueKind == JsonValueKind.False) return false;
        return null;
    }

    public static int Int(JsonElement e, string name, int fallback = 0)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return fallback;
        return v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : fallback;
    }

    public static long Long(JsonElement e, string name, long fallback = 0)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return fallback;
        return v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : fallback;
    }

    public static long? LongN(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return null;
        return v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : null;
    }

    public static JsonElement? Obj(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return null;
        return v.ValueKind == JsonValueKind.Object ? v : null;
    }

    public static IEnumerable<JsonElement> Arr(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) yield break;
        if (v.ValueKind != JsonValueKind.Array) yield break;
        foreach (var item in v.EnumerateArray()) yield return item;
    }
}

public sealed partial class Api
{
    private static ChatPeer? ParsePeer(JsonElement? e)
    {
        if (e == null) return null;
        var p = e.Value;
        return new ChatPeer
        {
            Id = J.Str0(p, "id"),
            DisplayName = J.Str(p, "displayName"),
            Username = J.Str(p, "username"),
            LastSeenAt = J.LongN(p, "lastSeenAt"),
            LastReadAt = J.LongN(p, "lastReadAt"),
            AvatarUrl = J.Str(p, "avatarUrl"),
        };
    }

    private static ChatItem ParseChat(JsonElement j)
    {
        return new ChatItem
        {
            Id = J.Str0(j, "id"),
            Kind = J.Str0(j, "kind", "direct"),
            Name = J.Str0(j, "name"),
            Visibility = J.Str(j, "visibility"),
            OwnerId = J.Str0(j, "ownerId"),
            IsOwner = J.Bool(j, "isOwner"),
            Role = J.Str0(j, "role", "member"),
            MemberCount = J.Int(j, "memberCount"),
            LastMessage = J.Str(j, "lastMessage"),
            LastMessageKind = J.Str(j, "lastMessageKind"),
            LastMessageAt = J.LongN(j, "lastMessageAt"),
            UpdatedAt = J.Long(j, "updatedAt"),
            UnreadCount = J.Int(j, "unreadCount"),
            Muted = J.Bool(j, "muted"),
            Archived = J.Bool(j, "archived"),
            Pinned = J.Bool(j, "pinned"),
            PinnedAt = J.LongN(j, "pinnedAt"),
            Peer = ParsePeer(J.Obj(j, "peer")),
            AvatarUrl = J.Str(j, "avatarUrl"),
        };
    }

    private static StoryMedia? ParseStoryMedia(JsonElement? e)
    {
        if (e == null) return null;
        var m = e.Value;
        return new StoryMedia
        {
            Id = J.Str0(m, "id"),
            Kind = J.Str0(m, "kind", "photo"),
            Url = J.Str(m, "url"),
            Expired = J.Bool(m, "expired"),
        };
    }

    private static ChatStory ParseStory(JsonElement j)
    {
        var story = new ChatStory
        {
            Id = J.Str0(j, "id"),
            UserId = J.Str0(j, "userId"),
            DisplayName = J.Str(j, "displayName"),
            AvatarUrl = J.Str(j, "avatarUrl"),
            Caption = J.Str0(j, "caption"),
            Kind = J.Str0(j, "kind", "photo"),
            CreatedAt = J.Long(j, "createdAt"),
            Viewed = J.Bool(j, "viewed"),
            Mine = J.Bool(j, "mine"),
        };
        foreach (var item in J.Arr(j, "items"))
        {
            story.Items.Add(new StorySlideItem
            {
                Media = ParseStoryMedia(J.Obj(item, "media")),
                Kind = J.Str0(item, "kind", "photo"),
                Caption = J.Str0(item, "caption"),
            });
        }
        return story;
    }

    private static FolderRule? ParseRule(JsonElement? e)
    {
        if (e == null) return null;
        var r = e.Value;
        return new FolderRule
        {
            Kind = J.Str(r, "kind"),
            Unread = J.BoolN(r, "unread"),
            Muted = J.BoolN(r, "muted"),
            Contacts = J.BoolN(r, "contacts"),
        };
    }

    private static ChatFolder ParseFolder(JsonElement j) => new()
    {
        Id = J.Str0(j, "id"),
        Name = J.Str0(j, "name"),
        Icon = J.Str(j, "icon"),
        IncludeRule = ParseRule(J.Obj(j, "includeRule")),
        Position = J.Int(j, "position"),
    };

    private static Dictionary<string, object?> RuleBody(string rule) => rule switch
    {
        "group" => new() { ["kind"] = "group" },
        "channel" => new() { ["kind"] = "channel" },
        "unread" => new() { ["unread"] = true },
        _ => new() { ["kind"] = "direct" },
    };

    private static ChatItem ParseChatResponse(JsonElement root)
    {
        var chat = J.Obj(root, "chat");
        return chat != null ? ParseChat(chat.Value) : new ChatItem();
    }

    public async Task<List<ChatItem>> FetchChatsAsync(string token)
    {
        using var doc = await SendAsync(HttpMethod.Get, "/api/chats", token: token).ConfigureAwait(false);
        var list = new List<ChatItem>();
        foreach (var item in J.Arr(doc.RootElement, "chats")) list.Add(ParseChat(item));
        return list;
    }

    public async Task<List<ChatStory>> FetchStoriesAsync(string token)
    {
        using var doc = await SendAsync(HttpMethod.Get, "/api/stories", token: token).ConfigureAwait(false);
        var list = new List<ChatStory>();
        foreach (var item in J.Arr(doc.RootElement, "stories")) list.Add(ParseStory(item));
        return list;
    }

    public async Task<List<ChatFolder>> FetchFoldersAsync(string token)
    {
        using var doc = await SendAsync(HttpMethod.Get, "/api/folders", token: token).ConfigureAwait(false);
        var list = new List<ChatFolder>();
        foreach (var item in J.Arr(doc.RootElement, "folders")) list.Add(ParseFolder(item));
        return list;
    }

    public async Task<ChatFolder> CreateFolderAsync(string token, string name, string icon, string rule)
    {
        var body = new Dictionary<string, object?>
        {
            ["name"] = name,
            ["icon"] = icon,
            ["includeRule"] = RuleBody(rule),
        };
        using var doc = await SendAsync(HttpMethod.Post, "/api/folders", body, token).ConfigureAwait(false);
        var folder = J.Obj(doc.RootElement, "folder");
        return folder != null ? ParseFolder(folder.Value) : new ChatFolder();
    }

    public async Task<ChatFolder> UpdateFolderAsync(string token, string id, string name, string icon, string? rule)
    {
        var body = new Dictionary<string, object?> { ["name"] = name, ["icon"] = icon };
        if (rule != null) body["includeRule"] = RuleBody(rule);
        using var doc = await SendAsync(new HttpMethod("PATCH"), "/api/folders/" + id, body, token).ConfigureAwait(false);
        var folder = J.Obj(doc.RootElement, "folder");
        return folder != null ? ParseFolder(folder.Value) : new ChatFolder();
    }

    public async Task DeleteFolderAsync(string token, string id)
    {
        using var _ = await SendAsync(HttpMethod.Delete, "/api/folders/" + id, token: token).ConfigureAwait(false);
    }

    public async Task<ChatItem> SetChatPinnedAsync(string token, string id, bool pinned)
    {
        var body = new Dictionary<string, object?> { ["pinned"] = pinned };
        using var doc = await SendAsync(HttpMethod.Post, "/api/chats/" + id + "/pin", body, token).ConfigureAwait(false);
        return ParseChatResponse(doc.RootElement);
    }

    public async Task<ChatItem> SetChatArchivedAsync(string token, string id, bool archived)
    {
        var body = new Dictionary<string, object?> { ["archived"] = archived };
        using var doc = await SendAsync(HttpMethod.Post, "/api/chats/" + id + "/archive", body, token).ConfigureAwait(false);
        return ParseChatResponse(doc.RootElement);
    }

    public async Task<ChatItem> SetChatMutedAsync(string token, string id, bool muted)
    {
        var body = new Dictionary<string, object?> { ["muted"] = muted };
        using var doc = await SendAsync(HttpMethod.Post, "/api/chats/" + id + "/mute", body, token).ConfigureAwait(false);
        return ParseChatResponse(doc.RootElement);
    }

    public async Task MarkChatReadAsync(string token, string id)
    {
        using var _ = await SendAsync(HttpMethod.Post, "/api/chats/" + id + "/read", new Dictionary<string, object?>(), token).ConfigureAwait(false);
    }

    public async Task<ChatItem> MarkChatUnreadAsync(string token, string id)
    {
        using var doc = await SendAsync(HttpMethod.Post, "/api/chats/" + id + "/unread", new Dictionary<string, object?>(), token).ConfigureAwait(false);
        return ParseChatResponse(doc.RootElement);
    }

    public async Task<ChatItem> CreateChatAsync(string token, string kind, string name, string visibility)
    {
        var body = new Dictionary<string, object?> { ["kind"] = kind, ["name"] = name, ["visibility"] = visibility };
        using var doc = await SendAsync(HttpMethod.Post, "/api/chats", body, token).ConfigureAwait(false);
        return ParseChatResponse(doc.RootElement);
    }

    public async Task DeleteChatAsync(string token, string id)
    {
        using var _ = await SendAsync(HttpMethod.Delete, "/api/chats/" + id, token: token).ConfigureAwait(false);
    }

    public async Task LeaveChatAsync(string token, string id)
    {
        using var _ = await SendAsync(HttpMethod.Post, "/api/chats/" + id + "/leave", new Dictionary<string, object?>(), token).ConfigureAwait(false);
    }

    public async Task ViewStoryAsync(string token, string id)
    {
        using var _ = await SendAsync(HttpMethod.Post, "/api/stories/" + id + "/view", new Dictionary<string, object?>(), token).ConfigureAwait(false);
    }

    public async Task ReactStoryAsync(string token, string id, string emoji)
    {
        var body = new Dictionary<string, object?> { ["emoji"] = emoji };
        using var _ = await SendAsync(HttpMethod.Post, "/api/stories/" + id + "/reactions", body, token).ConfigureAwait(false);
    }

    public async Task ReplyStoryAsync(string token, string id, string replyBody)
    {
        var body = new Dictionary<string, object?> { ["body"] = replyBody };
        using var _ = await SendAsync(HttpMethod.Post, "/api/stories/" + id + "/reply", body, token).ConfigureAwait(false);
    }
}
