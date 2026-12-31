using System.Globalization;
using System.Text.Json;
using FChat.Windows.Controls;
using FChat.Windows.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.UI;
using FontWeight = Windows.UI.Text.FontWeight;

namespace FChat.Windows.Views;

public sealed partial class ChatsView
{
    private static readonly string[] ConvReactions =
    {
        "\U0001F44D", "\u2764\uFE0F", "\U0001F602", "\U0001F62E",
        "\U0001F622", "\U0001F525", "\U0001F44E", "\U0001F389",
    };

    private Grid? _convRoot;
    private Grid? _convHeaderHost;
    private Grid? _convPinnedHost;
    private ScrollViewer? _convScroll;
    private StackPanel? _convMsgPanel;
    private Grid? _convTypingHost;
    private Grid? _convComposerHost;
    private Grid? _convPopupHost;
    private StackPanel? _convReplyHost;
    private StackPanel? _convEmojiHost;
    private Grid? _convActionHost;
    private TextBox? _convInput;
    private TextBlock? _convPlaceholder;

    private string _convChatId = "";
    private List<ChatMessage> _convMessages = new();
    private List<ChatMessage> _convPinned = new();
    private Dictionary<string, long> _convReads = new();
    private bool _convHasMore;
    private bool _convLoading = true;
    private bool _convLoadingOlder;
    private string? _convError;
    private string _convDraft = "";
    private ChatMessage? _convReplyTo;
    private bool _convSending;
    private bool _convPinnedHidden;
    private bool _convEmojiPanel;
    private ChatMessage? _convPopupMessage;
    private readonly Dictionary<string, (string Name, long At)> _convTyping = new();
    private long _convTypingSentAt;
    private DispatcherQueueTimer? _convPollTimer;
    private DispatcherQueueTimer? _convTypingTimer;

    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static string ConvTime(long ms) =>
        DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture);

    private static string ConvDuration(long? ms)
    {
        var total = Math.Max(0, (ms ?? 0) / 1000);
        return (total / 60) + ":" + (total % 60).ToString("00");
    }

    private static Color SenderColor(string id)
    {
        var palette = new[]
        {
            Design.C(0xFFB58CFF), Design.C(0xFF5DB4FF), Design.C(0xFF4FE0C4),
            Design.C(0xFFFF8FC7), Design.C(0xFFFFB86B), Design.C(0xFF9EE06A),
        };
        if (string.IsNullOrEmpty(id)) return palette[0];
        var hash = 0;
        foreach (var ch in id) hash = unchecked(hash * 31 + ch);
        return palette[Math.Abs(hash) % palette.Length];
    }

    private string ConvSubtitle(ChatItem chat)
    {
        if (chat.Kind == "fchat") return _t.OfficialChat;
        if (chat.Kind == "direct")
        {
            var peer = chat.Peer;
            if (peer?.LastSeenAt != null && NowMs() - peer.LastSeenAt.Value < 120000) return _t.Online;
            if (!string.IsNullOrWhiteSpace(peer?.Username)) return "@" + peer!.Username;
            return "";
        }
        return chat.MemberCount.ToString("N0", CultureInfo.InvariantCulture) + " " + _t.Members;
    }

    private string PreviewOfMessage(ChatMessage message)
    {
        if (message.DeletedAt != null) return _t.MessageDeleted;
        if (!string.IsNullOrWhiteSpace(message.Body)) return message.Body.Trim();
        return message.Kind switch
        {
            "photo" => _t.PreviewPhoto,
            "voice" => _t.PreviewVoice,
            "video" or "video_note" => _t.PreviewVideo,
            "audio" => _t.PreviewAudio,
            "document" => _t.PreviewDocument,
            "sticker" => _t.PreviewSticker,
            "poll" => _t.PreviewPoll,
            _ => "",
        };
    }

    // ---------- Open / close ----------

    private void SelectChat(ChatItem chat)
    {
        _selectedChat = chat;
        OpenConversation(chat);
    }

    private void OpenConversation(ChatItem chat)
    {
        if (_convChatId != chat.Id || _convRoot == null)
        {
            _convChatId = chat.Id;
            _convMessages = new();
            _convPinned = new();
            _convReads = new();
            _convHasMore = false;
            _convLoading = true;
            _convLoadingOlder = false;
            _convError = null;
            _convDraft = "";
            _convReplyTo = null;
            _convSending = false;
            _convPinnedHidden = false;
            _convEmojiPanel = false;
            _convPopupMessage = null;
            _convTyping.Clear();
            _convTypingSentAt = 0;
            BuildConversationShell();
            RenderConversationAll();
            _ = LoadConversationAsync(chat, false);
        }
        PlaceConversation();
    }

    private void CloseConversation()
    {
        _selectedChat = null;
        _convPopupMessage = null;
        _convTyping.Clear();
        if (_convRoot != null && _convRoot.Parent is Panel parent) parent.Children.Remove(_convRoot);
        _convLayer.Children.Clear();
        _convLayer.Visibility = Visibility.Collapsed;
        if (_desktop) UpdateDetail();
        RenderChats();
        if (_started) _ = LoadDataAsync(false);
    }

    private void PlaceConversation()
    {
        if (_convRoot == null) return;
        var active = _selectedChat != null && _convChatId == _selectedChat.Id;
        if (_desktop)
        {
            _convLayer.Visibility = Visibility.Collapsed;
            _convLayer.Children.Clear();
            if (active)
            {
                if (_convRoot.Parent is Panel old) old.Children.Remove(_convRoot);
                _detailHost.Children.Clear();
                _detailHost.Children.Add(_convRoot);
            }
            else
            {
                UpdateDetail();
            }
        }
        else if (active)
        {
            if (_convRoot.Parent is Panel old) old.Children.Remove(_convRoot);
            if (!_convLayer.Children.Contains(_convRoot)) _convLayer.Children.Add(_convRoot);
            _convLayer.Visibility = Visibility.Visible;
            _detailHost.Children.Clear();
        }
        else
        {
            _convLayer.Visibility = Visibility.Collapsed;
            _convLayer.Children.Clear();
        }
    }

    private void StartConversationTimers()
    {
        _convPollTimer?.Stop();
        _convPollTimer = DispatcherQueue.CreateTimer();
        _convPollTimer.Interval = TimeSpan.FromSeconds(15);
        _convPollTimer.IsRepeating = true;
        _convPollTimer.Tick += (_, _) =>
        {
            if (!_started || _selectedChat == null) return;
            if (_convChatId == _selectedChat.Id) _ = LoadConversationAsync(_selectedChat, false);
        };
        _convPollTimer.Start();

        _convTypingTimer?.Stop();
        _convTypingTimer = DispatcherQueue.CreateTimer();
        _convTypingTimer.Interval = TimeSpan.FromSeconds(1);
        _convTypingTimer.IsRepeating = true;
        _convTypingTimer.Tick += (_, _) =>
        {
            if (_convTyping.Count == 0) return;
            var now = NowMs();
            var expired = _convTyping.Where(kv => now - kv.Value.At > 5000).Select(kv => kv.Key).ToList();
            if (expired.Count == 0) return;
            foreach (var key in expired) _convTyping.Remove(key);
            RenderConversationTyping();
        };
        _convTypingTimer.Start();
    }

    private void StopConversationTimers()
    {
        _convPollTimer?.Stop();
        _convPollTimer = null;
        _convTypingTimer?.Stop();
        _convTypingTimer = null;
    }

    // ---------- Data ----------

    private async Task LoadConversationAsync(ChatItem chat, bool older)
    {
        if (_convChatId != chat.Id) return;
        try
        {
            if (!older)
            {
                var page = await _api.FetchMessagesAsync(_token, chat.Id, 50);
                if (_convChatId != chat.Id) return;
                var fresh = page.Messages;
                var oldestFresh = fresh.Count > 0 ? fresh[0].CreatedAt : long.MaxValue;
                var olderLoaded = _convMessages
                    .Where(m => m.CreatedAt < oldestFresh && !m.Id.StartsWith("local-") && fresh.All(f => f.Id != m.Id))
                    .ToList();
                _convMessages = olderLoaded.Concat(fresh).OrderBy(m => m.CreatedAt).ToList();
                _convHasMore = page.HasMore;
                _convReads = page.Reads.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.First().LastReadAt);
                try
                {
                    _convPinned = await _api.FetchPinnedMessagesAsync(_token, chat.Id);
                }
                catch
                {
                    // Pinned messages are optional.
                }
                if (chat.UnreadCount > 0)
                {
                    try
                    {
                        await _api.MarkChatReadAsync(_token, chat.Id);
                        chat.UnreadCount = 0;
                    }
                    catch
                    {
                        // Keep the read pointer for the next try.
                    }
                }
                _convError = null;
            }
            else
            {
                var oldest = _convMessages.FirstOrDefault(m => !m.Id.StartsWith("local-"));
                if (oldest == null) return;
                var page = await _api.FetchMessagesAsync(_token, chat.Id, 50, oldest.Id);
                if (_convChatId != chat.Id) return;
                _convMessages = page.Messages
                    .Concat(_convMessages)
                    .GroupBy(m => m.Id)
                    .Select(g => g.First())
                    .OrderBy(m => m.CreatedAt)
                    .ToList();
                _convHasMore = page.HasMore;
            }
            _convLoading = false;
        }
        catch (ApiException ex)
        {
            if (_convChatId != chat.Id) return;
            _convLoading = false;
            if (ex.Status == 401)
            {
                HandleError(ex);
                return;
            }
            if (_convMessages.Count == 0) _convError = ErrText(ex);
        }
        catch
        {
            _convLoading = false;
            if (_convMessages.Count == 0) _convError = _t.LoadFailed;
        }
        finally
        {
            _convLoadingOlder = false;
            if (_convChatId == chat.Id) RenderConversationAll();
        }
    }

    private async void LoadOlderConversation()
    {
        if (_convLoadingOlder || !_convHasMore || _selectedChat == null) return;
        _convLoadingOlder = true;
        RenderConversationMessages();
        await LoadConversationAsync(_selectedChat, true);
    }

    private void HandleRealtimeEvent(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || _convRoot == null || _selectedChat == null) return;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            var type = J.Str0(root, "type");
            var chatId = J.Str0(root, "chatId");
            if (type != "chat.refresh" && chatId != _convChatId) return;
            if (type == "chat.refresh" && !string.IsNullOrEmpty(chatId) && chatId != _convChatId) return;
            switch (type)
            {
                case "typing":
                {
                    var userId = J.Str0(root, "userId");
                    var name = J.Str0(root, "displayName", "User");
                    if (string.IsNullOrEmpty(userId) || userId == _me?.Id) return;
                    _convTyping[userId] = (name, NowMs());
                    RenderConversationTyping();
                    break;
                }
                case "message.new":
                {
                    var msgEl = J.Obj(root, "message");
                    if (msgEl == null) return;
                    var incoming = Api.ParseMessage(msgEl.Value);
                    _convMessages.RemoveAll(m =>
                        m.Id == incoming.Id || (incoming.ClientId != null && m.ClientId == incoming.ClientId));
                    _convMessages.Add(incoming);
                    _convMessages = _convMessages.OrderBy(m => m.CreatedAt).ToList();
                    _convTyping.Remove(incoming.SenderId);
                    RenderConversationMessages();
                    RenderConversationTyping();
                    if (_selectedChat != null)
                    {
                        _ = Task.Run(async () =>
                        {
                            try { await _api.MarkChatReadAsync(_token, _convChatId); } catch { }
                        });
                    }
                    break;
                }
                case "message.updated":
                case "poll.updated":
                {
                    var msgEl = J.Obj(root, "message");
                    if (msgEl == null) return;
                    var updated = Api.ParseMessage(msgEl.Value);
                    var index = _convMessages.FindIndex(m => m.Id == updated.Id);
                    if (index >= 0) _convMessages[index] = updated;
                    _convPinned.RemoveAll(m => m.Id == updated.Id);
                    if (updated.PinnedAt != null) _convPinned.Insert(0, updated);
                    RenderConversationMessages();
                    RenderConversationPinned();
                    break;
                }
                case "message.deleted":
                {
                    var messageId = J.Str0(root, "messageId");
                    foreach (var msg in _convMessages.Where(m => m.Id == messageId))
                    {
                        msg.Body = "";
                        msg.DeletedAt = NowMs();
                        msg.ReplyTo = null;
                        msg.Reactions = new();
                        msg.PinnedAt = null;
                    }
                    _convPinned.RemoveAll(m => m.Id == messageId);
                    RenderConversationMessages();
                    RenderConversationPinned();
                    if (_convPopupMessage?.Id == messageId) CloseConversationPopup();
                    break;
                }
                case "chat.read":
                {
                    var userId = J.Str0(root, "userId");
                    var lastReadAt = J.Long(root, "lastReadAt");
                    if (!string.IsNullOrEmpty(userId) && lastReadAt > 0)
                    {
                        _convReads[userId] = lastReadAt;
                        RenderConversationMessages();
                    }
                    break;
                }
                case "chat.refresh":
                {
                    if (_selectedChat != null) _ = LoadConversationAsync(_selectedChat, false);
                    break;
                }
            }
        }
        catch
        {
            // Ignore malformed events.
        }
    }

    // ---------- Shell ----------

    private void BuildConversationShell()
    {
        var root = new Grid
        {
            Background = ChatColors.Vertical(Design.C(0xFF0A0E20), Design.C(0xFF05060F)),
            Visibility = Visibility.Visible,
        };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(new Canvas { IsHitTestVisible = false, Opacity = 0 });

        _convHeaderHost = new Grid { Height = 62 };
        Grid.SetRow(_convHeaderHost, 0);
        root.Children.Add(_convHeaderHost);

        _convPinnedHost = new Grid();
        Grid.SetRow(_convPinnedHost, 1);
        root.Children.Add(_convPinnedHost);

        _convMsgPanel = new StackPanel { Spacing = 8, Padding = new Thickness(14, 10, 14, 8) };
        _convScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = _convMsgPanel,
        };
        Grid.SetRow(_convScroll, 2);
        root.Children.Add(_convScroll);

        _convTypingHost = new Grid { Padding = new Thickness(14, 0, 14, 4) };
        Grid.SetRow(_convTypingHost, 3);
        root.Children.Add(_convTypingHost);

        _convComposerHost = new Grid();
        Grid.SetRow(_convComposerHost, 4);
        root.Children.Add(_convComposerHost);

        _convPopupHost = new Grid { Visibility = Visibility.Collapsed };
        Grid.SetRow(_convPopupHost, 0);
        Grid.SetRowSpan(_convPopupHost, 5);
        root.Children.Add(_convPopupHost);

        BuildConversationComposer();
        _convRoot = root;
    }

    private void RenderConversationAll()
    {
        if (_convRoot == null) return;
        RenderConversationHeader();
        RenderConversationPinned();
        RenderConversationMessages();
        RenderConversationTyping();
        RenderConversationComposer();
        RenderConversationPopup();
    }

    // ---------- Header ----------

    private Border ConvIconButton(string data, double size, Color color, Action onClick, double box = 38)
    {
        var button = new Border
        {
            Width = box,
            Height = box,
            CornerRadius = new CornerRadius(box / 2),
            Background = Design.Solid(Design.C(0x01000000)),
            Child = Ic(data, size, color),
            VerticalAlignment = VerticalAlignment.Center,
        };
        OnTap(button, onClick);
        return button;
    }

    private void RenderConversationHeader()
    {
        if (_convHeaderHost == null) return;
        _convHeaderHost.Children.Clear();
        var chat = _selectedChat;
        if (chat == null) return;

        var grid = new Grid { Padding = new Thickness(6, 0, 6, 0), ColumnSpacing = 2 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var back = ConvIconButton(Design.Icons.ChevronLeft, 25, ChatColors.Text, CloseConversation);
        Grid.SetColumn(back, 0);
        grid.Children.Add(back);

        var avatar = ChatAvatarVisual(chat, 42);
        avatar.VerticalAlignment = VerticalAlignment.Center;
        avatar.Margin = new Thickness(2, 0, 8, 0);
        Grid.SetColumn(avatar, 1);
        grid.Children.Add(avatar);

        var names = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        titleRow.Children.Add(Txt(chat.Name.Length == 0 ? "FChat" : chat.Name, 17, "bold", ChatColors.Text, spacing: -8, ellipsis: true));
        if (chat.Kind == "fchat")
        {
            var badge = new Border
            {
                Width = 15,
                Height = 15,
                CornerRadius = new CornerRadius(8),
                Background = Design.Solid(Design.C(0xFF3D9CFF)),
                VerticalAlignment = VerticalAlignment.Center,
                Child = Ic(Design.Icons.Check, 9, Design.White, 2.6),
            };
            titleRow.Children.Add(badge);
        }
        names.Children.Add(titleRow);
        var subtitle = ConvSubtitle(chat);
        if (subtitle.Length > 0) names.Children.Add(Txt(subtitle, 11.5, "regular", ChatColors.Preview, ellipsis: true));
        Grid.SetColumn(names, 2);
        grid.Children.Add(names);

        var icons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        icons.Children.Add(ConvIconButton(Design.Icons.Video, 22, ChatColors.Time, () => ShowToast(_t.VideoCallLater)));
        icons.Children.Add(ConvIconButton(Design.Icons.Search, 21, ChatColors.Text, () => ShowToast(_t.ChatSearchLater)));
        icons.Children.Add(ConvIconButton(Design.Icons.Dots, 21, ChatColors.Text, () => OpenChatSheet(chat)));
        Grid.SetColumn(icons, 3);
        grid.Children.Add(icons);

        _convHeaderHost.Children.Add(grid);
    }

    // ---------- Pinned ----------

    private void RenderConversationPinned()
    {
        if (_convPinnedHost == null) return;
        _convPinnedHost.Children.Clear();
        _convPinnedHost.Margin = new Thickness(0);
        if (_convPinnedHidden) return;
        var message = _convPinned.FirstOrDefault(m => m.DeletedAt == null);
        if (message == null) return;

        var card = new Border
        {
            Margin = new Thickness(12, 4, 12, 4),
            Padding = new Thickness(10, 8, 6, 8),
            CornerRadius = new CornerRadius(14),
            Background = ChatColors.Vertical(Design.C(0xF7252B54), Design.C(0xF7171B3A)),
            BorderBrush = Design.Solid(Design.C(0x338C78FF)),
            BorderThickness = new Thickness(1),
        };
        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var bar = new Border { Width = 3, Height = 30, CornerRadius = new CornerRadius(2), Background = Design.Solid(Design.C(0xFF9B7BFF)), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(bar, 0);
        row.Children.Add(bar);
        var pin = Ic(Design.Icons.Pin, 15, ChatColors.Accent);
        pin.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(pin, 1);
        row.Children.Add(pin);

        var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Txt(_t.PinnedMessage, 12, "semibold", ChatColors.Accent));
        texts.Children.Add(Txt(PreviewOfMessage(message), 12.5, "regular", ChatColors.Text, ellipsis: true));
        Grid.SetColumn(texts, 2);
        row.Children.Add(texts);

        var close = ConvIconButton(Design.Icons.Close, 14, ChatColors.Preview, () => { _convPinnedHidden = true; RenderConversationPinned(); });
        Grid.SetColumn(close, 3);
        row.Children.Add(close);

        card.Child = row;
        _convPinnedHost.Children.Add(card);
    }

    // ---------- Messages ----------

    private bool IsReadByOthers(ChatItem chat, ChatMessage message)
    {
        if (chat.Kind == "direct")
        {
            var peerId = chat.Peer?.Id;
            long? peerRead = null;
            if (peerId != null && _convReads.TryGetValue(peerId, out var at)) peerRead = at;
            else peerRead = chat.Peer?.LastReadAt;
            return peerRead != null && peerRead >= message.CreatedAt;
        }
        if (chat.Kind == "group")
            return _convReads.Any(kv => kv.Key != _me?.Id && kv.Value >= message.CreatedAt);
        return false;
    }

    private void RenderConversationMessages()
    {
        if (_convMsgPanel == null || _convScroll == null || _selectedChat == null) return;
        var chat = _selectedChat;
        var atBottom = _convScroll.ScrollableHeight <= 1 || _convScroll.VerticalOffset >= _convScroll.ScrollableHeight - 60;
        var previousOffset = _convScroll.VerticalOffset;

        _convMsgPanel.Children.Clear();

        if (_convLoading && _convMessages.Count == 0)
        {
            var loading = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 10, Margin = new Thickness(0, 60, 0, 0) };
            var spinner = new BusySpinner { IsActive = true };
            spinner.SetSize(28);
            spinner.SetBrush(Design.Solid(ChatColors.Accent));
            loading.Children.Add(spinner);
            loading.Children.Add(Txt(_t.Loading, 13, "regular", ChatColors.Faint));
            _convMsgPanel.Children.Add(loading);
            return;
        }
        if (_convError != null && _convMessages.Count == 0)
        {
            var error = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 12, Margin = new Thickness(0, 60, 0, 0) };
            error.Children.Add(Txt(_convError, 13, "regular", ChatColors.Faint));
            var retry = new Border
            {
                Background = ChatColors.Linear(Design.C(0xFF8B5CF6), Design.C(0xFF3B82F6)),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 9, 16, 9),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = Txt(_t.Retry, 13, "semibold", Design.White),
            };
            OnTap(retry, () =>
            {
                _convLoading = true;
                _convError = null;
                RenderConversationMessages();
                _ = LoadConversationAsync(chat, false);
            });
            error.Children.Add(retry);
            _convMsgPanel.Children.Add(error);
            return;
        }
        if (_convMessages.Count == 0)
        {
            _convMsgPanel.Children.Add(new TextBlock
            {
                Text = _t.NoMessagesChat,
                Foreground = Design.Solid(ChatColors.Faint),
                FontSize = 13,
                FontFamily = Design.Font(_lang, "regular"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 60, 0, 0),
            });
            return;
        }

        if (_convHasMore)
        {
            var older = new Border
            {
                Background = Design.Solid(Design.C(0x331A2040)),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14, 6, 14, 6),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = Txt(_convLoadingOlder ? _t.Loading : _t.LoadOlder, 12, "medium", ChatColors.Accent),
            };
            OnTap(older, LoadOlderConversation);
            _convMsgPanel.Children.Add(older);
        }

        for (var i = 0; i < _convMessages.Count; i++)
        {
            var message = _convMessages[i];
            var prev = i > 0 ? _convMessages[i - 1] : null;
            var sameSender = prev != null && prev.SenderId == message.SenderId && message.CreatedAt - prev.CreatedAt < 300000;
            _convMsgPanel.Children.Add(BuildMessageRow(chat, message, sameSender));
        }

        _convScroll.UpdateLayout();
        if (atBottom) _convScroll.ChangeView(null, _convScroll.ScrollableHeight, null, true);
        else _convScroll.ChangeView(null, previousOffset, null, true);
    }

    private FrameworkElement BuildMessageRow(ChatItem chat, ChatMessage message, bool sameSender)
    {
        var mine = message.Pending || message.SenderId == _me?.Id;
        var deleted = message.DeletedAt != null;
        var shape = new CornerRadius(18, 18, mine ? 6 : 18, mine ? 18 : 6);

        Border bubble;
        if (deleted)
        {
            bubble = new Border
            {
                CornerRadius = shape,
                Background = Design.Solid(Design.C(0xB3151A36)),
                BorderBrush = Design.Solid(Design.C(0x22FFFFFF)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
            };
        }
        else if (mine)
        {
            bubble = new Border
            {
                CornerRadius = shape,
                Background = ChatColors.Linear3(Design.C(0xFF8452FF), Design.C(0xFF5F5DFF), Design.C(0xFF3F7DFF)),
                Padding = new Thickness(12, 8, 12, 8),
            };
        }
        else if (message.Kind == "sticker")
        {
            bubble = new Border { CornerRadius = shape, Padding = new Thickness(4) };
        }
        else
        {
            bubble = new Border
            {
                CornerRadius = shape,
                Background = Design.Solid(Design.C(0xE61A2040)),
                BorderBrush = Design.Solid(Design.C(0x26FFFFFF)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
            };
        }

        var body = new StackPanel { Orientation = Orientation.Vertical };
        if (deleted)
        {
            body.Children.Add(new TextBlock
            {
                Text = _t.MessageDeleted,
                Foreground = Design.Solid(ChatColors.Faint),
                FontSize = 13,
                FontStyle = global::Windows.UI.Text.FontStyle.Italic,
                FontFamily = Design.Font(_lang, "regular"),
            });
        }
        else
        {
            if (message.ReplyTo != null)
            {
                var reply = message.ReplyTo;
                var quote = new Border
                {
                    Background = Design.Solid(mine ? Design.C(0x33FFFFFF) : Design.C(0x33101328)),
                    BorderBrush = Design.Solid(mine ? Design.C(0xCCFFFFFF) : ChatColors.Accent),
                    BorderThickness = new Thickness(2.5, 0, 0, 0),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 0, 0, 6),
                };
                var quoteText = new StackPanel { Orientation = Orientation.Vertical };
                quoteText.Children.Add(Txt(reply.SenderName.Length == 0 ? _t.You : reply.SenderName, 11, "semibold", mine ? Design.C(0xFFE6DEFF) : ChatColors.Accent, ellipsis: true));
                quoteText.Children.Add(Txt(reply.Body.Length == 0 ? _t.MessageDeleted : reply.Body, 11.5, "regular", mine ? Design.C(0xE6FFFFFF) : ChatColors.Preview, ellipsis: true));
                quote.Child = quoteText;
                body.Children.Add(quote);
            }
            body.Children.Add(BuildBubbleContent(message, mine));
        }

        // Footer: time + read ticks.
        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 4,
            Margin = new Thickness(0, 3, 0, 0),
        };
        if (!deleted && message.EditedAt != null)
            footer.Children.Add(Txt("edited", 9.5, "regular", mine ? Design.C(0xCCFFFFFF) : ChatColors.Faint));
        footer.Children.Add(Txt(ConvTime(message.CreatedAt), 10, "regular", mine ? Design.C(0xD9FFFFFF) : Design.C(0xFFA9A8CC)));
        if (mine && !deleted)
        {
            var read = !message.Pending && IsReadByOthers(chat, message);
            var tickColor = message.Pending ? Design.C(0x80FFFFFF) : read ? Design.C(0xFFBFE0FF) : Design.C(0x99FFFFFF);
            footer.Children.Add(Ic(Design.Icons.CheckDouble, 14, tickColor));
        }
        body.Children.Add(footer);
        bubble.Child = body;

        OnTap(bubble, () => { }, onRight: () => OpenMessageMenu(message), onHold: () => OpenMessageMenu(message), hover: false);

        var content = new StackPanel
        {
            Orientation = Orientation.Vertical,
            MaxWidth = 286,
            HorizontalAlignment = mine ? HorizontalAlignment.Right : HorizontalAlignment.Left,
        };
        if (!mine && !sameSender)
        {
            var senderName = Txt(message.SenderName, 12.5, "semibold", SenderColor(message.SenderId));
            senderName.Margin = new Thickness(6, 0, 0, 3);
            content.Children.Add(senderName);
        }
        content.Children.Add(bubble);

        if (!deleted && message.Reactions.Count > 0)
        {
            var pills = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 4, 0, 0) };
            foreach (var reaction in message.Reactions)
            {
                var pill = new Border
                {
                    CornerRadius = new CornerRadius(999),
                    Background = Design.Solid(Design.C(0xD9151A36)),
                    BorderBrush = Design.Solid(reaction.Mine ? Design.C(0x889B7BFF) : Design.C(0x26FFFFFF)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(9, 4, 9, 4),
                };
                var pillRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
                pillRow.Children.Add(new TextBlock { Text = reaction.Emoji, FontSize = 13, Foreground = Design.Solid(Design.White) });
                pillRow.Children.Add(Txt(reaction.Count.ToString(), 11.5, "semibold", reaction.Mine ? ChatColors.Accent : ChatColors.Text));
                pill.Child = pillRow;
                var emoji = reaction.Emoji;
                OnTap(pill, () => ToggleReaction(message, emoji));
                pills.Children.Add(pill);
            }
            var plus = new Border
            {
                CornerRadius = new CornerRadius(999),
                Background = Design.Solid(Design.C(0x99151A36)),
                BorderBrush = Design.Solid(Design.C(0x26FFFFFF)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 3, 7, 3),
                Child = Txt("+", 13, "semibold", ChatColors.Preview),
            };
            OnTap(plus, () => OpenMessageMenu(message));
            pills.Children.Add(plus);
            content.Children.Add(pills);
        }

        if (mine)
        {
            var wrap = new Grid();
            wrap.Children.Add(content);
            return wrap;
        }

        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (!sameSender)
        {
            var avatarUrl = chat.Kind == "direct" ? chat.Peer?.AvatarUrl : null;
            var avatar = AvatarCircle(message.SenderName, avatarUrl, 34, 12);
            avatar.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(avatar, 0);
            row.Children.Add(avatar);
        }
        else
        {
            var spacer = new Border { Width = 34, Height = 1 };
            Grid.SetColumn(spacer, 0);
            row.Children.Add(spacer);
        }
        Grid.SetColumn(content, 1);
        row.Children.Add(content);
        return row;
    }

    private FrameworkElement BuildBubbleContent(ChatMessage message, bool mine)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical };
        var media = message.Media;
        var hasCaption = !string.IsNullOrWhiteSpace(message.Body) && message.Kind != "text" && message.Kind != "poll";
        switch (message.Kind)
        {
            case "photo":
                stack.Children.Add(BuildPhoto(media, 230, 190));
                break;
            case "sticker":
                stack.Children.Add(BuildPhoto(media, 150, 150));
                break;
            case "video":
            case "video_note":
                stack.Children.Add(BuildVideo(media));
                break;
            case "voice":
            case "audio":
                stack.Children.Add(BuildAudio(media, message.Kind));
                break;
            case "document":
                stack.Children.Add(BuildDocument(media));
                break;
            case "poll":
                stack.Children.Add(BuildPoll(message.Poll));
                break;
        }
        if (hasCaption)
        {
            var caption = Txt(message.Body, 14, "regular", Design.C(0xFFF5F3FF), wrap: true);
            caption.Margin = new Thickness(0, 6, 0, 0);
            stack.Children.Add(caption);
        }
        if (message.Kind == "text" && !string.IsNullOrWhiteSpace(message.Body))
            stack.Children.Add(Txt(message.Body, 14.5, "regular", Design.C(0xFFF5F3FF), wrap: true));
        if (message.Kind == "text" && message.Preview != null)
        {
            var card = BuildLinkPreview(message.Preview);
            card.Margin = new Thickness(0, 7, 0, 0);
            stack.Children.Add(card);
        }
        return stack;
    }

    private FrameworkElement BuildPhoto(ChatMessageMedia? media, double width, double height)
    {
        var box = new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(12),
            Background = Design.Solid(Design.C(0x6610142A)),
        };
        var url = media?.Url;
        if (media == null || media.Expired || string.IsNullOrWhiteSpace(url))
        {
            var expired = Txt(_t.FileExpired, 12, "regular", ChatColors.Faint);
            expired.HorizontalAlignment = HorizontalAlignment.Center;
            expired.VerticalAlignment = VerticalAlignment.Center;
            box.Child = expired;
            return box;
        }
        var img = RemoteImage(url);
        if (img != null)
            box.Child = new Image { Source = img, Stretch = Stretch.UniformToFill };
        return box;
    }

    private FrameworkElement BuildVideo(ChatMessageMedia? media)
    {
        var box = new Border
        {
            Width = 230,
            Height = 128,
            CornerRadius = new CornerRadius(12),
            Background = ChatColors.Linear3(Design.C(0xFF3B2A78), Design.C(0xFF6952C9), Design.C(0xFFE08C6B)),
        };
        var grid = new Grid();
        if (media?.Url != null && !media.Expired)
        {
            var img = RemoteImage(media.Url);
            if (img != null) grid.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill, Opacity = 0.45 });
        }
        var play = new Border
        {
            Width = 46,
            Height = 46,
            CornerRadius = new CornerRadius(23),
            Background = Design.Solid(Design.C(0x66FFFFFF)),
            BorderBrush = Design.Solid(Design.C(0x55FFFFFF)),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = Ic(Design.Icons.Play, 19, Design.White),
        };
        grid.Children.Add(play);
        var chip = new Border
        {
            Background = Design.Solid(Design.C(0x99101328)),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(6, 2, 6, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(7),
            Child = Txt(media?.Expired == true ? _t.FileExpired : ConvDuration(media?.DurationMs), 10.5, "medium", Design.White),
        };
        grid.Children.Add(chip);
        box.Child = grid;
        return box;
    }

    private FrameworkElement BuildAudio(ChatMessageMedia? media, string kind)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9, MaxWidth = 220 };
        var circle = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(17),
            Background = ChatColors.Linear(Design.C(0xFF9B6BFF), Design.C(0xFF5B6BFF)),
            Child = Ic(kind == "audio" ? Design.Icons.Music : Design.Icons.Mic, 16, Design.White),
        };
        row.Children.Add(circle);
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2.5, VerticalAlignment = VerticalAlignment.Center };
        var heights = new[] { 7.0, 13, 9, 17, 11, 15, 8, 14, 10, 16, 9, 12, 7, 13 };
        foreach (var h in heights)
            bars.Children.Add(new Border { Width = 2.5, Height = h, CornerRadius = new CornerRadius(2), Background = Design.Solid(Design.C(0x88FFFFFF)) });
        row.Children.Add(bars);
        row.Children.Add(Txt(media?.Expired == true ? _t.FileExpired : ConvDuration(media?.DurationMs), 11, "regular", Design.C(0xFFE9E7FF)));
        return row;
    }

    private FrameworkElement BuildDocument(ChatMessageMedia? media)
    {
        var box = new Border
        {
            CornerRadius = new CornerRadius(11),
            Background = Design.Solid(Design.C(0x33FFFFFF)),
            Padding = new Thickness(8),
            MaxWidth = 220,
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        var tile = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(10),
            Background = Design.Solid(Design.C(0xFF6F52E8)),
            Child = Ic(Design.Icons.Document, 18, Design.White),
        };
        row.Children.Add(tile);
        var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Txt(string.IsNullOrWhiteSpace(media?.FileName) ? _t.PreviewDocument : media!.FileName!, 12.5, "medium", Design.C(0xFFF5F3FF), ellipsis: true));
        if (media?.Expired == true) texts.Children.Add(Txt(_t.FileExpired, 10.5, "regular", ChatColors.Faint));
        row.Children.Add(texts);
        box.Child = row;
        return box;
    }

    private FrameworkElement BuildPoll(ChatPoll? poll)
    {
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 5 };
        if (poll == null) return stack;
        stack.Children.Add(Txt(poll.Question, 14, "semibold", Design.C(0xFFF5F3FF), wrap: true));
        foreach (var option in poll.Options)
        {
            var optionBox = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = Design.Solid(option.Voted ? Design.C(0x556F52E8) : Design.C(0x33101328)),
                Padding = new Thickness(8, 5, 8, 5),
            };
            var optionRow = new Grid();
            optionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            optionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            optionRow.Children.Add(Txt(option.Text, 12.5, "regular", Design.C(0xFFECEBFF), wrap: true));
            var votes = Txt(option.Votes.ToString(), 11, "regular", ChatColors.Preview);
            Grid.SetColumn(votes, 1);
            optionRow.Children.Add(votes);
            optionBox.Child = optionRow;
            stack.Children.Add(optionBox);
        }
        return stack;
    }

    private FrameworkElement BuildLinkPreview(ChatLinkPreview preview)
    {
        string? host = null;
        if (Uri.TryCreate(preview.Url, UriKind.Absolute, out var uri)) host = uri.Host.StartsWith("www.") ? uri.Host[4..] : uri.Host;
        var card = new Border
        {
            CornerRadius = new CornerRadius(12),
            Background = Design.Solid(Design.C(0x66101328)),
            BorderBrush = Design.Solid(Design.C(0x1FFFFFFF)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(7),
            MaxWidth = 270,
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        if (!string.IsNullOrWhiteSpace(preview.ImageUrl))
        {
            var img = RemoteImage(preview.ImageUrl);
            if (img != null)
            {
                var imageBox = new Border
                {
                    Width = 58,
                    Height = 58,
                    CornerRadius = new CornerRadius(9),
                    Child = new Image { Source = img, Stretch = Stretch.UniformToFill },
                };
                row.Children.Add(imageBox);
            }
        }
        var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var title = !string.IsNullOrWhiteSpace(preview.Title) ? preview.Title! : host ?? preview.Url;
        var titleText = Txt(title, 12.5, "semibold", Design.C(0xFFF5F3FF), wrap: true);
        titleText.MaxLines = 2;
        titleText.TextTrimming = TextTrimming.CharacterEllipsis;
        texts.Children.Add(titleText);
        if (!string.IsNullOrWhiteSpace(preview.Description))
            texts.Children.Add(Txt(preview.Description!, 11, "regular", ChatColors.Preview, ellipsis: true));
        var siteRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        siteRow.Children.Add(Txt(!string.IsNullOrWhiteSpace(preview.SiteName) ? preview.SiteName! : host ?? "", 10.5, "regular", ChatColors.Faint, ellipsis: true));
        siteRow.Children.Add(Ic(Design.Icons.External, 11, ChatColors.Faint));
        texts.Children.Add(siteRow);
        row.Children.Add(texts);
        card.Child = row;
        return card;
    }

    // ---------- Typing ----------

    private void RenderConversationTyping()
    {
        if (_convTypingHost == null) return;
        _convTypingHost.Children.Clear();
        if (_convTyping.Count == 0 || _selectedChat?.Kind == "fchat") return;
        var name = _convTyping.Values.First().Name;
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(AvatarCircle(name, null, 30, 11));
        var pill = new Border
        {
            CornerRadius = new CornerRadius(16),
            Background = Design.Solid(Design.C(0xCC151A36)),
            BorderBrush = Design.Solid(Design.C(0x1FFFFFFF)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 8, 12, 8),
        };
        var inner = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        inner.Children.Add(Txt("\u2022 \u2022 \u2022", 12, "bold", ChatColors.Accent));
        inner.Children.Add(Txt(name + " " + _t.IsTyping, 12, "regular", ChatColors.Preview));
        pill.Child = inner;
        row.Children.Add(pill);
        _convTypingHost.Children.Add(row);
    }

    // ---------- Composer ----------

    private void BuildConversationComposer()
    {
        if (_convComposerHost == null) return;
        _convComposerHost.Children.Clear();
        var root = new StackPanel { Padding = new Thickness(10, 4, 10, 8), Spacing = 6 };

        _convReplyHost = new StackPanel { Spacing = 6 };
        root.Children.Add(_convReplyHost);

        _convEmojiHost = new StackPanel { Spacing = 6 };
        root.Children.Add(_convEmojiHost);

        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var plus = new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(21),
            Background = Design.Solid(Design.C(0xCC151A36)),
            BorderBrush = Design.Solid(Design.C(0x2EFFFFFF)),
            BorderThickness = new Thickness(1),
            Child = Ic(Design.Icons.Plus, 20, ChatColors.Text),
        };
        OnTap(plus, () => ShowToast(_t.ComposerLater));
        Grid.SetColumn(plus, 0);
        row.Children.Add(plus);

        var pill = new Border
        {
            MinHeight = 44,
            CornerRadius = new CornerRadius(22),
            Background = ChatColors.Linear3(Design.C(0xF0252B52), Design.C(0xF0141830), Design.C(0xF00E1226)),
            BorderBrush = ChatColors.Linear(Design.C(0x38B0A0FF), Design.C(0x14B0A0FF), true),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 0, 4, 0),
        };
        var pillGrid = new Grid { ColumnSpacing = 2 };
        pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var inputHost = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 0, 6) };
        _convPlaceholder = new TextBlock
        {
            Text = _t.TypeMessage,
            Foreground = Design.Solid(ChatColors.Faint),
            FontSize = 13.5,
            FontFamily = Design.Font(_lang, "regular"),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        inputHost.Children.Add(_convPlaceholder);
        _convInput = new TextBox
        {
            Text = _convDraft,
            FontSize = 13.5,
            FontFamily = Design.Font(_lang, "regular"),
            VerticalAlignment = VerticalAlignment.Center,
            MaxLength = 2000,
            AcceptsReturn = false,
            TextWrapping = TextWrapping.NoWrap,
        };
        StyleFlatBox(_convInput);
        inputHost.Children.Add(_convInput);
        _convInput.TextChanged += (_, _) =>
        {
            _convDraft = _convInput?.Text ?? "";
            if (_convPlaceholder != null)
                _convPlaceholder.Visibility = _convDraft.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            RenderConversationAction();
            if (_convDraft.Trim().Length > 0 && _selectedChat?.Kind != "fchat" && _realtime != null)
            {
                var now = NowMs();
                if (now - _convTypingSentAt > 2500)
                {
                    _convTypingSentAt = now;
                    _ = _realtime.SendTypingAsync(_convChatId);
                }
            }
        };
        _convInput.KeyDown += (_, e) =>
        {
            if (e.Key == global::Windows.System.VirtualKey.Enter)
            {
                e.Handled = true;
                SendConversationMessage();
            }
        };
        Grid.SetColumn(inputHost, 0);
        pillGrid.Children.Add(inputHost);

        var smile = ConvIconButton(Design.Icons.Smile, 19, ChatColors.Preview, () =>
        {
            _convEmojiPanel = !_convEmojiPanel;
            RenderConversationComposer();
        }, 34);
        Grid.SetColumn(smile, 1);
        pillGrid.Children.Add(smile);
        var clip = ConvIconButton(Design.Icons.Paperclip, 18, ChatColors.Preview, () =>
        {
            ShowToast(_selectedChat?.Kind == "fchat" ? _t.ChatReadOnly : _t.AttachmentsLater);
        }, 34);
        Grid.SetColumn(clip, 2);
        pillGrid.Children.Add(clip);
        pill.Child = pillGrid;
        Grid.SetColumn(pill, 1);
        row.Children.Add(pill);

        _convActionHost = new Grid { VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(_convActionHost, 2);
        row.Children.Add(_convActionHost);

        root.Children.Add(row);
        _convComposerHost.Children.Add(root);
    }

    private void RenderConversationComposer()
    {
        if (_convComposerHost == null || _selectedChat == null || _convReplyHost == null || _convEmojiHost == null) return;
        var chat = _selectedChat;
        var readOnly = chat.Kind == "fchat";

        if (_convPlaceholder != null)
        {
            _convPlaceholder.Text = readOnly ? _t.ChatReadOnly : _t.TypeMessage;
            _convPlaceholder.Visibility = _convDraft.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        if (_convInput != null) _convInput.IsEnabled = !readOnly;

        _convReplyHost.Children.Clear();
        if (_convReplyTo != null)
        {
            var reply = _convReplyTo;
            var strip = new Border
            {
                CornerRadius = new CornerRadius(12),
                Background = Design.Solid(Design.C(0xE61A2040)),
                BorderBrush = Design.Solid(Design.C(0x338C78FF)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 4, 6),
            };
            var stripGrid = new Grid { ColumnSpacing = 8 };
            stripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            stripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var bar = new Border { Width = 2.5, Height = 26, CornerRadius = new CornerRadius(2), Background = Design.Solid(ChatColors.Accent), VerticalAlignment = VerticalAlignment.Center };
            stripGrid.Children.Add(bar);
            var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Txt(_t.ReplyingTo + " " + reply.SenderName, 11, "semibold", ChatColors.Accent));
            texts.Children.Add(Txt(PreviewOfMessage(reply), 11.5, "regular", ChatColors.Preview, ellipsis: true));
            Grid.SetColumn(texts, 1);
            stripGrid.Children.Add(texts);
            var close = ConvIconButton(Design.Icons.Close, 14, ChatColors.Preview, () =>
            {
                _convReplyTo = null;
                RenderConversationComposer();
            }, 32);
            Grid.SetColumn(close, 2);
            stripGrid.Children.Add(close);
            strip.Child = stripGrid;
            _convReplyHost.Children.Add(strip);
        }

        _convEmojiHost.Children.Clear();
        if (_convEmojiPanel && !readOnly)
        {
            var bar = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background = Design.Solid(Design.C(0xD9151A36)),
                Padding = new Thickness(6, 4, 6, 4),
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            var emojis = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            foreach (var emoji in ConvReactions)
            {
                var item = new Border
                {
                    Width = 36,
                    Height = 36,
                    CornerRadius = new CornerRadius(18),
                    Child = new TextBlock { Text = emoji, FontSize = 20, Foreground = Design.Solid(Design.White) },
                };
                var picked = emoji;
                OnTap(item, () => AppendEmoji(picked));
                emojis.Children.Add(item);
            }
            bar.Child = emojis;
            _convEmojiHost.Children.Add(bar);
        }

        RenderConversationAction();
    }

    private void AppendEmoji(string emoji)
    {
        if (_selectedChat?.Kind == "fchat") return;
        _convDraft += emoji;
        if (_convInput != null)
        {
            _convInput.Text = _convDraft;
            _convInput.SelectionStart = _convDraft.Length;
        }
    }

    private void RenderConversationAction()
    {
        if (_convActionHost == null) return;
        _convActionHost.Children.Clear();
        var readOnly = _selectedChat?.Kind == "fchat";
        if (_convDraft.Trim().Length > 0 && !readOnly)
        {
            var send = new Border
            {
                Width = 42,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = ChatColors.Linear(Design.C(0xFF9A5CFF), Design.C(0xFF5B6BFF)),
                Child = _convSending
                    ? new BusySpinner { IsActive = true, Width = 18, Height = 18 }
                    : Ic(Design.Icons.Send, 18, Design.White),
            };
            OnTap(send, SendConversationMessage);
            _convActionHost.Children.Add(send);
        }
        else
        {
            var mic = new Border
            {
                Width = 42,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = ChatColors.Linear(Design.C(0xFF9A5CFF), Design.C(0xFF5B6BFF)),
                Child = Ic(Design.Icons.Mic, 19, Design.White),
            };
            OnTap(mic, () => ShowToast(readOnly == true ? _t.ChatReadOnly : _t.VoiceLater));
            _convActionHost.Children.Add(mic);
        }
    }

    private async void SendConversationMessage()
    {
        var chat = _selectedChat;
        if (chat == null || _convInput == null) return;
        var text = (_convInput.Text ?? "").Trim();
        if (text.Length == 0 || _convSending || chat.Kind == "fchat") return;
        var clientId = Guid.NewGuid().ToString();
        var replyId = _convReplyTo?.Id;
        var replyMessage = _convReplyTo;

        _convDraft = "";
        _convInput.Text = "";
        _convReplyTo = null;
        _convSending = true;
        RenderConversationComposer();

        var temp = new ChatMessage
        {
            Id = "local-" + clientId,
            ChatId = chat.Id,
            SenderId = _me?.Id ?? "",
            SenderName = string.IsNullOrWhiteSpace(_me?.DisplayName) ? _t.You : _me!.DisplayName!,
            Body = text,
            Kind = "text",
            CreatedAt = NowMs(),
            ClientId = clientId,
            Pending = true,
            ReplyTo = replyMessage == null ? null : new ChatReply
            {
                Id = replyMessage.Id,
                SenderName = replyMessage.SenderName,
                Body = PreviewOfMessage(replyMessage),
                Kind = replyMessage.Kind,
                Deleted = replyMessage.DeletedAt != null,
            },
        };
        _convMessages.Add(temp);
        _convMessages = _convMessages.OrderBy(m => m.CreatedAt).ToList();
        RenderConversationMessages();

        try
        {
            var sent = await _api.SendMessageAsync(_token, chat.Id, text, clientId, replyId);
            if (_convChatId != chat.Id) return;
            _convMessages.RemoveAll(m => m.ClientId == clientId && m.Id.StartsWith("local-"));
            _convMessages.RemoveAll(m => m.Id == sent.Id);
            _convMessages.Add(sent);
            _convMessages = _convMessages.OrderBy(m => m.CreatedAt).ToList();
        }
        catch (ApiException ex)
        {
            if (_convChatId == chat.Id)
            {
                _convMessages.RemoveAll(m => m.ClientId == clientId && m.Id.StartsWith("local-"));
                _convDraft = text;
                if (_convInput != null) _convInput.Text = text;
                _convReplyTo = replyMessage;
            }
            if (ex.Status == 401) HandleError(ex);
            else ShowToast(ErrText(ex));
        }
        finally
        {
            _convSending = false;
            if (_convChatId == chat.Id)
            {
                RenderConversationComposer();
                RenderConversationMessages();
            }
        }
    }

    // ---------- Message actions ----------

    private void OpenMessageMenu(ChatMessage message)
    {
        _convPopupMessage = message;
        RenderConversationPopup();
    }

    private void CloseConversationPopup()
    {
        _convPopupMessage = null;
        if (_convPopupHost != null)
        {
            _convPopupHost.Visibility = Visibility.Collapsed;
            _convPopupHost.Children.Clear();
        }
    }

    private void RenderConversationPopup()
    {
        if (_convPopupHost == null) return;
        _convPopupHost.Children.Clear();
        var message = _convPopupMessage;
        if (message == null)
        {
            _convPopupHost.Visibility = Visibility.Collapsed;
            return;
        }
        var chat = _selectedChat;
        var readOnly = chat?.Kind == "fchat";
        _convPopupHost.Visibility = Visibility.Visible;

        var backdrop = new Border { Background = Design.Solid(Design.C(0x99000000)) };
        OnTap(backdrop, CloseConversationPopup, hover: false);
        _convPopupHost.Children.Add(backdrop);

        var card = new Border
        {
            Background = ChatColors.Linear3(Design.C(0xF0252B52), Design.C(0xF0141830), Design.C(0xF00E1226)),
            BorderBrush = ChatColors.Linear(Design.C(0x42B0A0FF), Design.C(0x16B0A0FF), true),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(22),
            Padding = new Thickness(14),
            Margin = new Thickness(12, 0, 12, 18),
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        var stack = new StackPanel { Orientation = Orientation.Vertical, Spacing = 4 };
        if (!readOnly && message.DeletedAt == null)
        {
            var emojis = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 0, 6) };
            foreach (var emoji in ConvReactions)
            {
                var active = message.Reactions.Any(r => r.Emoji == emoji && r.Mine);
                var cell = new Border
                {
                    Width = 34,
                    Height = 34,
                    CornerRadius = new CornerRadius(17),
                    Background = Design.Solid(active ? Design.C(0x668B5CF6) : Design.C(0x331A2040)),
                    Child = new TextBlock
                    {
                        Text = emoji,
                        FontSize = 18,
                        Foreground = Design.Solid(Design.White),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                };
                var picked = emoji;
                OnTap(cell, () => ToggleReaction(message, picked));
                emojis.Children.Add(cell);
            }
            stack.Children.Add(emojis);

            stack.Children.Add(ConvMenuRow(Design.Icons.Reply, _t.Reply, false, () =>
            {
                _convReplyTo = message;
                CloseConversationPopup();
                RenderConversationComposer();
            }));
            stack.Children.Add(ConvMenuRow(Design.Icons.Pin, message.PinnedAt != null ? _t.Unpin : _t.Pin, false, () => ToggleMessagePin(message)));
            if (!string.IsNullOrWhiteSpace(message.Body))
            {
                stack.Children.Add(ConvMenuRow(Design.Icons.Copy, _t.Copy, false, () =>
                {
                    try
                    {
                        var package = new DataPackage();
                        package.SetText(message.Body);
                        Clipboard.SetContent(package);
                        ShowToast(_t.Copied);
                    }
                    catch
                    {
                        // Clipboard can be busy.
                    }
                    CloseConversationPopup();
                }));
            }
            if (message.SenderId == _me?.Id)
                stack.Children.Add(ConvMenuRow(Design.Icons.Trash, _t.DeleteMessage, true, () => DeleteConversationMessage(message)));
        }
        card.Child = stack;
        _convPopupHost.Children.Add(card);
    }

    private FrameworkElement ConvMenuRow(string icon, string label, bool danger, Action onClick)
    {
        var color = danger ? ChatColors.Danger : ChatColors.Text;
        var row = new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(6, 9, 6, 9),
            Background = Design.Solid(Design.C(0x01000000)),
        };
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        line.Children.Add(Ic(icon, 17, color));
        line.Children.Add(Txt(label, 13.5, "medium", color));
        row.Child = line;
        OnTap(row, onClick);
        return row;
    }

    private async void ToggleReaction(ChatMessage message, string emoji)
    {
        if (_selectedChat?.Kind == "fchat" || message.DeletedAt != null || message.Id.StartsWith("local-")) return;
        CloseConversationPopup();
        try
        {
            var updated = await _api.ReactMessageAsync(_token, message.Id, emoji);
            if (_convChatId != _selectedChat?.Id) return;
            var index = _convMessages.FindIndex(m => m.Id == updated.Id);
            if (index >= 0) _convMessages[index] = updated;
            RenderConversationMessages();
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
    }

    private async void ToggleMessagePin(ChatMessage message)
    {
        if (_selectedChat?.Kind == "fchat" || message.DeletedAt != null) return;
        CloseConversationPopup();
        var next = message.PinnedAt == null;
        try
        {
            var updated = await _api.SetMessagePinnedAsync(_token, message.Id, next);
            if (_convChatId != _selectedChat?.Id) return;
            var index = _convMessages.FindIndex(m => m.Id == updated.Id);
            if (index >= 0) _convMessages[index] = updated;
            _convPinned.RemoveAll(m => m.Id == updated.Id);
            if (updated.PinnedAt != null) _convPinned.Insert(0, updated);
            _convPinnedHidden = false;
            RenderConversationPinned();
            RenderConversationMessages();
            ShowToast(_t.ChatUpdated);
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
    }

    private async void DeleteConversationMessage(ChatMessage message)
    {
        if (_selectedChat?.Kind == "fchat" || message.DeletedAt != null) return;
        CloseConversationPopup();
        try
        {
            await _api.DeleteMessageAsync(_token, message.Id);
            if (_convChatId != _selectedChat?.Id) return;
            var target = _convMessages.FirstOrDefault(m => m.Id == message.Id);
            if (target != null)
            {
                target.Body = "";
                target.DeletedAt = NowMs();
                target.ReplyTo = null;
                target.Reactions = new();
                target.PinnedAt = null;
            }
            _convPinned.RemoveAll(m => m.Id == message.Id);
            RenderConversationPinned();
            RenderConversationMessages();
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
    }
}
