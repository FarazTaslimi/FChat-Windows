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

public sealed class ChatMessageMedia
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "photo";
    public string? MimeType { get; set; }
    public string? FileName { get; set; }
    public long? DurationMs { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string? Url { get; set; }
    public bool Expired { get; set; }
}

public sealed class ChatLinkPreview
{
    public string Url { get; set; } = "";
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? SiteName { get; set; }
}

public sealed class ChatReply
{
    public string Id { get; set; } = "";
    public string SenderName { get; set; } = "";
    public string Body { get; set; } = "";
    public string Kind { get; set; } = "text";
    public bool Deleted { get; set; }
}

public sealed class ChatReaction
{
    public string Emoji { get; set; } = "";
    public int Count { get; set; }
    public bool Mine { get; set; }
}

public sealed class ChatPollOption
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
    public int Votes { get; set; }
    public bool Voted { get; set; }
}

public sealed class ChatPoll
{
    public string Question { get; set; } = "";
    public int TotalVotes { get; set; }
    public List<ChatPollOption> Options { get; set; } = new();
}

public sealed class ChatMessage
{
    public string Id { get; set; } = "";
    public string ChatId { get; set; } = "";
    public string SenderId { get; set; } = "";
    public string SenderName { get; set; } = "User";
    public string Body { get; set; } = "";
    public string Kind { get; set; } = "text";
    public ChatMessageMedia? Media { get; set; }
    public long CreatedAt { get; set; }
    public long? EditedAt { get; set; }
    public long? DeletedAt { get; set; }
    public ChatReply? ReplyTo { get; set; }
    public List<ChatReaction> Reactions { get; set; } = new();
    public long? PinnedAt { get; set; }
    public string? ClientId { get; set; }
    public string? ForwardedFromId { get; set; }
    public ChatLinkPreview? Preview { get; set; }
    public ChatPoll? Poll { get; set; }
    public bool Pending { get; set; }
    public bool HasReactions => Reactions.Count > 0;
}

public sealed class ChatRead
{
    public string UserId { get; set; } = "";
    public long LastReadAt { get; set; }
}

public sealed class ChatMessagesPage
{
    public ChatItem Chat { get; set; } = new();
    public List<ChatMessage> Messages { get; set; } = new();
    public List<ChatRead> Reads { get; set; } = new();
    public bool HasMore { get; set; }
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

    private static ChatMessageMedia? ParseMessageMedia(JsonElement? e)
    {
        if (e == null) return null;
        var m = e.Value;
        return new ChatMessageMedia
        {
            Id = J.Str0(m, "id"),
            Kind = J.Str0(m, "kind", "photo"),
            MimeType = J.Str(m, "mimeType"),
            FileName = J.Str(m, "fileName"),
            DurationMs = J.LongN(m, "durationMs"),
            Width = J.LongN(m, "width") is long w ? (int?)w : null,
            Height = J.LongN(m, "height") is long h ? (int?)h : null,
            Url = J.Str(m, "url"),
            Expired = J.Bool(m, "expired"),
        };
    }

    private static ChatLinkPreview? ParseLinkPreview(JsonElement? e)
    {
        if (e == null) return null;
        var p = e.Value;
        var url = J.Str(p, "url");
        if (string.IsNullOrEmpty(url)) return null;
        return new ChatLinkPreview
        {
            Url = url!,
            Title = J.Str(p, "title"),
            Description = J.Str(p, "description"),
            ImageUrl = J.Str(p, "imageUrl"),
            SiteName = J.Str(p, "siteName"),
        };
    }

    private static ChatReply? ParseReply(JsonElement? e)
    {
        if (e == null) return null;
        var r = e.Value;
        return new ChatReply
        {
            Id = J.Str0(r, "id"),
            SenderName = J.Str0(r, "senderName"),
            Body = J.Str0(r, "body"),
            Kind = J.Str0(r, "kind", "text"),
            Deleted = J.Bool(r, "deleted"),
        };
    }

    private static ChatPoll? ParsePoll(JsonElement? e)
    {
        if (e == null) return null;
        var p = e.Value;
        var poll = new ChatPoll
        {
            Question = J.Str0(p, "question"),
            TotalVotes = J.Int(p, "totalVotes"),
        };
        foreach (var item in J.Arr(p, "options"))
        {
            poll.Options.Add(new ChatPollOption
            {
                Id = J.Str0(item, "id"),
                Text = J.Str0(item, "text"),
                Votes = J.Int(item, "votes"),
                Voted = J.Bool(item, "voted"),
            });
        }
        return poll;
    }

    public static ChatMessage ParseMessage(JsonElement j)
    {
        var msg = new ChatMessage
        {
            Id = J.Str0(j, "id"),
            ChatId = J.Str0(j, "chatId"),
            SenderId = J.Str0(j, "senderId"),
            SenderName = J.Str0(j, "senderName", "User"),
            Body = J.Str0(j, "body"),
            Kind = J.Str0(j, "kind", "text"),
            Media = ParseMessageMedia(J.Obj(j, "media")),
            CreatedAt = J.Long(j, "createdAt"),
            EditedAt = J.LongN(j, "editedAt"),
            DeletedAt = J.LongN(j, "deletedAt"),
            ReplyTo = ParseReply(J.Obj(j, "replyTo")),
            PinnedAt = J.LongN(j, "pinnedAt"),
            ClientId = J.Str(j, "clientId"),
            ForwardedFromId = J.Str(j, "forwardedFromId"),
            Preview = ParseLinkPreview(J.Obj(j, "preview")),
            Poll = ParsePoll(J.Obj(j, "poll")),
        };
        foreach (var item in J.Arr(j, "reactions"))
        {
            var emoji = J.Str(item, "emoji");
            if (string.IsNullOrEmpty(emoji)) continue;
            msg.Reactions.Add(new ChatReaction
            {
                Emoji = emoji!,
                Count = J.Int(item, "count"),
                Mine = J.Bool(item, "mine"),
            });
        }
        return msg;
    }

    private static ChatMessage ParseMessageResponse(JsonElement root)
    {
        var message = J.Obj(root, "message");
        return message != null ? ParseMessage(message.Value) : new ChatMessage();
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

    public async Task<ChatMessagesPage> FetchMessagesAsync(string token, string chatId, int limit = 50, string? before = null)
    {
        var path = "/api/chats/" + chatId + "/messages?limit=" + limit;
        if (!string.IsNullOrWhiteSpace(before)) path += "&before=" + Uri.EscapeDataString(before!);
        using var doc = await SendAsync(HttpMethod.Get, path, token: token).ConfigureAwait(false);
        var page = new ChatMessagesPage();
        var chat = J.Obj(doc.RootElement, "chat");
        if (chat != null) page.Chat = ParseChat(chat.Value);
        foreach (var item in J.Arr(doc.RootElement, "messages")) page.Messages.Add(ParseMessage(item));
        foreach (var item in J.Arr(doc.RootElement, "reads"))
        {
            page.Reads.Add(new ChatRead
            {
                UserId = J.Str0(item, "userId"),
                LastReadAt = J.Long(item, "lastReadAt"),
            });
        }
        page.HasMore = J.Bool(doc.RootElement, "hasMore");
        return page;
    }

    public async Task<List<ChatMessage>> FetchPinnedMessagesAsync(string token, string chatId)
    {
        using var doc = await SendAsync(HttpMethod.Get, "/api/chats/" + chatId + "/pinned", token: token).ConfigureAwait(false);
        var list = new List<ChatMessage>();
        foreach (var item in J.Arr(doc.RootElement, "messages")) list.Add(ParseMessage(item));
        return list;
    }

    public async Task<ChatMessage> SendMessageAsync(string token, string chatId, string body, string clientId, string? replyToId = null)
    {
        var payload = new Dictionary<string, object?> { ["body"] = body, ["clientId"] = clientId };
        if (!string.IsNullOrWhiteSpace(replyToId)) payload["replyToId"] = replyToId;
        using var doc = await SendAsync(HttpMethod.Post, "/api/chats/" + chatId + "/messages", payload, token).ConfigureAwait(false);
        return ParseMessageResponse(doc.RootElement);
    }

    public async Task<ChatMessage> ReactMessageAsync(string token, string messageId, string emoji)
    {
        var payload = new Dictionary<string, object?> { ["emoji"] = emoji };
        using var doc = await SendAsync(HttpMethod.Post, "/api/messages/" + messageId + "/reactions", payload, token).ConfigureAwait(false);
        return ParseMessageResponse(doc.RootElement);
    }

    public async Task<ChatMessage> SetMessagePinnedAsync(string token, string messageId, bool pinned)
    {
        using var doc = await SendAsync(pinned ? HttpMethod.Post : HttpMethod.Delete, "/api/messages/" + messageId + "/pin", token: token).ConfigureAwait(false);
        return ParseMessageResponse(doc.RootElement);
    }

    public async Task DeleteMessageAsync(string token, string messageId)
    {
        using var _ = await SendAsync(HttpMethod.Delete, "/api/messages/" + messageId, token: token).ConfigureAwait(false);
    }
}
