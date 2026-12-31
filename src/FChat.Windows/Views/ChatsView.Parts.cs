using FChat.Windows.Controls;
using FChat.Windows.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using FontWeight = Windows.UI.Text.FontWeight;

namespace FChat.Windows.Views;

public sealed class StoryGroup
{
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public List<ChatStory> Stories { get; set; } = new();
    public bool IsMine { get; set; }
}

public sealed class ViewerSlide
{
    public ChatStory Story { get; set; } = new();
    public StorySlideItem? Item { get; set; }
}

public sealed class NotifEntry
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Action { get; set; } = "";
    public string Sub { get; set; } = "";
    public string TimeText { get; set; } = "";
    public long SortKey { get; set; }
    public string IconData { get; set; } = Design.Icons.ChatBubble;
    public Color GradA { get; set; }
    public Color GradB { get; set; }
    public ChatItem? Chat { get; set; }
    public ChatStory? Story { get; set; }
}

public sealed partial class ChatsView
{
    private static readonly string[] FolderIconKeys =
    {
        "user", "group", "channel", "unread", "folder", "star",
        "heart", "music", "game", "work", "chat", "bell",
    };

    // ---------- Layout ----------

    private void BuildRoot()
    {
        _root.Background = ChatColors.Radial(Design.C(0xFF13162C), Design.C(0xFF04060E));
        _layoutHost.HorizontalAlignment = HorizontalAlignment.Stretch;
        _layoutHost.VerticalAlignment = VerticalAlignment.Stretch;
        _root.Children.Add(_layoutHost);

        _leftFrame.Background = Design.Solid(Design.C(0xFF04060E));
        _leftFrame.BorderBrush = Design.Solid(Design.C(0x24A09CE6));
        _leftView.Child = _canvas;
        _leftFrame.Child = _leftView;
        _rightView.Child = _rightCanvas;
        _layoutHost.Children.Add(_leftFrame);
        _layoutHost.Children.Add(_rightView);

        BuildCanvas();
    }

    private void BuildCanvas()
    {
        _canvas.Background = ChatColors.Vertical(Design.C(0xFF0A0E20), Design.C(0xFF05060F));

        _canvas.Children.Add(_blobCanvas);
        _canvas.Children.Add(_main);
        _canvas.Children.Add(_convLayer);
        _canvas.Children.Add(_menuLayer);
        _canvas.Children.Add(_sheetLayer);
        _canvas.Children.Add(_toastHost);
        _canvas.Children.Add(_notifLayer);
        _canvas.Children.Add(_viewerLayer);
        _canvas.Children.Add(_dialogLayer);

        _main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Top area: header, stories, filters.
        var top = new StackPanel { Orientation = Orientation.Vertical };
        _topBarHost.Height = 50;
        _topBarHost.Margin = new Thickness(22, 6, 17, 0);
        top.Children.Add(_topBarHost);

        _storyScroll.Margin = new Thickness(0, 14, 0, 0);
        _storyScroll.Padding = new Thickness(11, 0, 11, 0);
        _storyScroll.Content = _storyStack;
        top.Children.Add(_storyScroll);

        _filterScroll.Margin = new Thickness(0, 12, 0, 0);
        _filterScroll.Padding = new Thickness(8, 0, 8, 0);
        _filterScroll.Content = _filterStack;
        top.Children.Add(_filterScroll);

        Grid.SetRow(top, 0);
        _main.Children.Add(top);

        // Chat list.
        _listScroll.Content = _chatStack;
        _listHost.Margin = new Thickness(0, 12, 0, 0);
        Grid.SetRow(_listHost, 1);
        _main.Children.Add(_listHost);

        // Bottom navigation.
        BuildNav();
        Grid.SetRow(_navHost, 2);
        _main.Children.Add(_navHost);

        // Right pane.
        _rightCanvas.Children.Add(_detailHost);

        _convLayer.Background = ChatColors.Vertical(Design.C(0xFF0A0E20), Design.C(0xFF05060F));
        _convLayer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _convLayer.VerticalAlignment = VerticalAlignment.Stretch;
        _menuLayer.Background = Design.Solid(Design.C(0x01000000));
        _sheetLayer.Background = Design.Solid(Design.C(0x80000000));
        _notifLayer.Background = ChatColors.Vertical(Design.C(0xFF0D1024), Design.C(0xFF070B19));
        _viewerLayer.Background = Design.Solid(Design.C(0xFF05060D));
        _dialogLayer.Background = Design.Solid(Design.C(0x99000000));
        _toastHost.IsHitTestVisible = false;
        _toastHost.Visibility = Visibility.Collapsed;
        _menuLayer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _menuLayer.VerticalAlignment = VerticalAlignment.Stretch;
        _sheetLayer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _sheetLayer.VerticalAlignment = VerticalAlignment.Stretch;
        _notifLayer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _notifLayer.VerticalAlignment = VerticalAlignment.Stretch;
        _viewerLayer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _viewerLayer.VerticalAlignment = VerticalAlignment.Stretch;
        _dialogLayer.HorizontalAlignment = HorizontalAlignment.Stretch;
        _dialogLayer.VerticalAlignment = VerticalAlignment.Stretch;
    }

    private void Relayout(double w, double h)
    {
        if (w <= 0 || h <= 0) return;
        _viewportW = w;
        _viewportH = h;
        _desktop = w >= DesktopBreakpoint;
        _compact = w < TabletBreakpoint;

        if (_desktop)
        {
            _scale = Math.Clamp(Math.Min(w / 1500.0, h / 860.0), 1.0, 1.45);
            var margin = 14 * _scale;
            var frameH = h - margin * 2;
            var leftW = DesignWidth * _scale;
            var leftX = margin;
            var rightX = leftX + leftW + 14 * _scale;
            var rightW = Math.Max(200, w - rightX - margin);

            _leftFrame.Width = leftW;
            _leftFrame.Height = frameH;
            _leftFrame.CornerRadius = new CornerRadius(28 * _scale);
            _leftFrame.BorderThickness = new Thickness(1);
            Canvas.SetLeft(_leftFrame, leftX);
            Canvas.SetTop(_leftFrame, margin);
            _leftView.Width = leftW;
            _leftView.Height = frameH;
            _canvas.Width = DesignWidth;
            _canvas.Height = frameH / _scale;

            _rightView.Visibility = Visibility.Visible;
            _rightView.Width = rightW;
            _rightView.Height = frameH;
            Canvas.SetLeft(_rightView, rightX);
            Canvas.SetTop(_rightView, margin);
            _rightCanvas.Width = rightW / _scale;
            _rightCanvas.Height = frameH / _scale;
            _rightView.RenderTransformOrigin = new Point(0, 0);
        }
        else if (_compact)
        {
            _scale = w / DesignWidth;
            _leftFrame.Width = w;
            _leftFrame.Height = h;
            _leftFrame.CornerRadius = new CornerRadius(0);
            _leftFrame.BorderThickness = new Thickness(0);
            Canvas.SetLeft(_leftFrame, 0);
            Canvas.SetTop(_leftFrame, 0);
            _leftView.Width = w;
            _leftView.Height = h;
            _canvas.Width = DesignWidth;
            _canvas.Height = h / _scale;
            _rightView.Visibility = Visibility.Collapsed;
        }
        else
        {
            _scale = Math.Clamp(Math.Min(w / 820.0, h / 700.0), 1.0, 1.35);
            var frameW = DesignWidth * _scale;
            var margin = 12 * _scale;
            var frameH = h - margin * 2;
            var x = (w - frameW) / 2;
            _leftFrame.Width = frameW;
            _leftFrame.Height = frameH;
            _leftFrame.CornerRadius = new CornerRadius(34 * _scale);
            _leftFrame.BorderThickness = new Thickness(1);
            Canvas.SetLeft(_leftFrame, x);
            Canvas.SetTop(_leftFrame, margin);
            _leftView.Width = frameW;
            _leftView.Height = frameH;
            _canvas.Width = DesignWidth;
            _canvas.Height = frameH / _scale;
            _rightView.Visibility = Visibility.Collapsed;
        }

        LayoutBlobs();
        UpdateDetail();
        PlaceConversation();
    }

    private void LayoutBlobs()
    {
        _blobCanvas.Children.Clear();
        var w = _canvas.Width;
        var h = _canvas.Height;
        if (w <= 0 || h <= 0) return;

        var arc = new Ellipse
        {
            Width = w * 1.24,
            Height = w * 1.24,
            Fill = ChatColors.Radial(Design.C(0xFF5B2FD3), Design.C(0x000D1230)),
            Opacity = 0.9,
        };
        Canvas.SetLeft(arc, w * 0.2 - w * 0.62);
        Canvas.SetTop(arc, -h * 0.02 - w * 0.62);
        _blobCanvas.Children.Add(arc);

        var glow = new Ellipse
        {
            Width = w * 0.8,
            Height = w * 0.8,
            Fill = ChatColors.Radial(Design.C(0x998444FF), Design.C(0x005C34DC)),
            Opacity = 0.8,
        };
        Canvas.SetLeft(glow, w * 0.16 - w * 0.4);
        Canvas.SetTop(glow, h * 0.04 - w * 0.4);
        _blobCanvas.Children.Add(glow);

        var low = new Ellipse
        {
            Width = w * 1.2,
            Height = w * 1.2,
            Fill = ChatColors.Radial(Design.C(0x1F783CDC), Design.C(0x00783CDC)),
        };
        Canvas.SetLeft(low, w * 0.06 - w * 0.6);
        Canvas.SetTop(low, h * 0.84 - w * 0.6);
        _blobCanvas.Children.Add(low);
    }

    // ---------- Drawing helpers ----------

    private static FontWeight WeightOf(string weight) => weight switch
    {
        "extrabold" => FontWeights.ExtraBold,
        "bold" => FontWeights.Bold,
        "semibold" => FontWeights.SemiBold,
        "medium" => FontWeights.Medium,
        _ => FontWeights.Normal,
    };

    private TextBlock Txt(string text, double size, string weight, Color color, int spacing = 0, bool wrap = false, bool ellipsis = false, TextAlignment align = TextAlignment.Left)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = WeightOf(weight),
            FontFamily = Design.Font(_lang, weight),
            Foreground = Design.Solid(color),
            CharacterSpacing = spacing,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = ellipsis ? TextTrimming.CharacterEllipsis : TextTrimming.None,
            TextAlignment = align,
        };
    }

    private Icon Ic(string data, double size, Color color, double thickness = 2)
    {
        var icon = new Icon(data, thickness);
        icon.SetSize(size);
        icon.SetBrush(Design.Solid(color));
        return icon;
    }

    private static Border LineDivider() => new()
    {
        Height = 1,
        Background = Design.Solid(Design.C(0x14FFFFFF)),
        Margin = new Thickness(8, 4, 8, 4),
    };

    private Border GlassCard(double radius, double pad, UIElement child, double borderAlpha = 0.26)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(radius),
            Padding = new Thickness(pad),
            Background = ChatColors.Linear3(Design.C(0xF0252B52), Design.C(0xF0141830), Design.C(0xF00E1226)),
            BorderBrush = ChatColors.Linear(Design.WithAlpha(Design.C(0xFFB0A0FF), borderAlpha), Design.WithAlpha(Design.C(0xFFB0A0FF), borderAlpha * 0.35), true),
            BorderThickness = new Thickness(1),
            Child = child,
        };
    }

    private static void OnTap(FrameworkElement el, Action onClick, Action? onRight = null, Action? onHold = null, bool hover = true)
    {
        el.Tapped += (_, e) =>
        {
            e.Handled = true;
            onClick();
        };
        if (onRight != null)
        {
            el.RightTapped += (_, e) =>
            {
                e.Handled = true;
                onRight();
            };
        }
        if (onHold != null)
        {
            el.Holding += (_, e) =>
            {
                if (e.HoldingState.ToString() == "Started")
                {
                    e.Handled = true;
                    onHold();
                }
            };
        }
        if (hover)
        {
            el.PointerEntered += (_, _) => el.Opacity = 0.88;
            el.PointerExited += (_, _) => el.Opacity = 1.0;
        }
    }

    private static BitmapImage? RemoteImage(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? new BitmapImage(uri) : null;
    }

    private static Brush Gradient(Color a, Color b) => ChatColors.Linear(a, b);

    private Border AvatarCircle(string name, string? avatarUrl, double size, double fontSize)
    {
        var box = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = Gradient(Design.C(0xFF8F5BFF), Design.C(0xFF5A45FF)),
        };
        var img = RemoteImage(avatarUrl);
        if (img != null)
        {
            box.Child = new Image { Source = img, Stretch = Stretch.UniformToFill };
        }
        else
        {
            box.Child = new TextBlock
            {
                Text = Initials(name),
                Foreground = Design.Solid(Design.White),
                FontSize = fontSize,
                FontWeight = FontWeights.Bold,
                FontFamily = Design.Font(_lang, "bold"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
        }
        return box;
    }

    private Border ChatAvatarVisual(ChatItem chat, double size)
    {
        var box = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
        };
        var (a, b) = ChatGradient(chat);
        box.Background = Gradient(a, b);
        var img = RemoteImage(chat.AvatarUrl);
        if (img != null)
        {
            box.Child = new Image { Source = img, Stretch = Stretch.UniformToFill };
        }
        else if (chat.Kind == "direct")
        {
            box.Child = new TextBlock
            {
                Text = Initials(chat.Name),
                Foreground = Design.Solid(Design.White),
                FontSize = size * 0.34,
                FontWeight = FontWeights.Bold,
                FontFamily = Design.Font(_lang, "bold"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
        }
        else
        {
            box.Child = Ic(ChatKindIcon(chat.Kind), size * 0.5, Design.White);
        }
        return box;
    }

    private Border FolderIconTile(string? icon, double size)
    {
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = Gradient(Design.C(0xFF2A2456), Design.C(0xFF151734)),
            Child = Ic(FolderIconData(icon), size * 0.5, Design.C(0xFFC7B8FF)),
        };
    }

    private Border StoryRingAvatar(string name, string? avatarUrl, double size)
    {
        var inner = AvatarCircle(name, avatarUrl, size - 8, size * 0.28);
        inner.HorizontalAlignment = HorizontalAlignment.Center;
        inner.VerticalAlignment = VerticalAlignment.Center;
        var dark = new Border
        {
            Width = size - 4,
            Height = size - 4,
            CornerRadius = new CornerRadius((size - 4) / 2),
            Background = Design.Solid(Design.C(0xFF080C1B)),
            Padding = new Thickness(2),
            Child = inner,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = ChatColors.Linear3(Design.C(0xFF9E49FF), Design.C(0xFF6C4DFF), Design.C(0xFF4F7DFF)),
            Padding = new Thickness(2),
            Child = dark,
        };
    }

    private Border SmallBadge(string text, double height, double fontSize)
    {
        return new Border
        {
            Height = height,
            MinWidth = height,
            CornerRadius = new CornerRadius(999),
            Background = Gradient(Design.C(0xFFA14CFF), Design.C(0xFF7D44FF)),
            Padding = new Thickness(5, 0, 5, 0),
            Child = new TextBlock
            {
                Text = text,
                Foreground = Design.Solid(Design.White),
                FontSize = fontSize,
                FontWeight = FontWeights.Bold,
                FontFamily = Design.Font(_lang, "bold"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
    }

    // ---------- Domain helpers ----------

    private static string FolderRuleKey(ChatFolder? folder)
    {
        var rule = folder?.IncludeRule;
        if (rule == null) return "direct";
        if (rule.Unread == true) return "unread";
        return rule.Kind switch
        {
            "group" => "group",
            "channel" => "channel",
            _ => "direct",
        };
    }

    private string FolderRuleLabel(ChatFolder folder)
    {
        return FolderRuleKey(folder) switch
        {
            "group" => _t.RuleGroups,
            "channel" => _t.RuleChannels,
            "unread" => _t.RuleUnread,
            _ => _t.RuleDirect,
        };
    }

    private string FolderDisplayName(ChatFolder folder)
    {
        var key = FolderRuleKey(folder);
        var fallback = key switch
        {
            "group" => "Groups",
            "channel" => "Channels",
            "unread" => "Unread",
            _ => "Personal",
        };
        if (folder.Name == fallback)
        {
            return key switch
            {
                "group" => _t.Groups,
                "channel" => _t.Channels,
                "unread" => _t.Unread,
                _ => _t.Personal,
            };
        }
        return folder.Name;
    }

    private static string FolderIconData(string? icon)
    {
        return (icon ?? "").Trim().ToLowerInvariant() switch
        {
            "user" or "personal" => Design.Icons.FolderUser,
            "group" or "groups" => Design.Icons.FolderGroup,
            "channel" or "channels" => Design.Icons.FolderChannel,
            "unread" => Design.Icons.FolderUnread,
            "star" => Design.Icons.Star,
            "heart" => Design.Icons.Heart,
            "music" => Design.Icons.Music,
            "game" => Design.Icons.Gamepad,
            "work" => Design.Icons.Work,
            "chat" => Design.Icons.ChatBubble,
            "bell" => Design.Icons.Bell,
            _ => Design.Icons.Folder,
        };
    }

    private static string ChatKindIcon(string kind) => kind switch
    {
        "group" => Design.Icons.FolderGroup,
        "channel" => Design.Icons.FolderChannel,
        "saved" => Design.Icons.Archive,
        "fchat" => Design.Icons.ChatFill,
        _ => Design.Icons.ChatBubble,
    };

    private static (Color A, Color B) ChatGradient(ChatItem chat) => chat.Kind switch
    {
        "group" => (Design.C(0xFF4C9CFF), Design.C(0xFF6939FF)),
        "channel" => (Design.C(0xFFFF55D6), Design.C(0xFF894DFF)),
        "saved" => (Design.C(0xFF2F8BFF), Design.C(0xFF5B45FF)),
        "fchat" => (Design.C(0xFF8F5BFF), Design.C(0xFF5545FF)),
        _ => (Design.C(0xFF8B5CF6), Design.C(0xFF5B45FF)),
    };

    private static string Initials(string? name)
    {
        var clean = (name ?? "").Trim();
        if (clean.Length == 0) return "FC";
        var parts = clean.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var letters = string.Concat(parts.Take(2).Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0])));
        return letters.Length == 0 ? "FC" : letters;
    }

    private static List<ChatItem> SortChats(IEnumerable<ChatItem> list)
    {
        return list
            .OrderByDescending(c => c.Pinned)
            .ThenByDescending(c => c.LastMessageAt ?? c.UpdatedAt)
            .ToList();
    }

    private static List<ChatItem> ApplyFolder(List<ChatItem> list, ChatFolder? folder)
    {
        if (folder == null) return SortChats(list);
        var rule = folder.IncludeRule;
        if (rule == null) return new();
        var filtered = list.Where(chat =>
        {
            var ok = true;
            if (rule.Kind != null) ok = ok && chat.Kind == rule.Kind;
            if (rule.Unread == true) ok = ok && chat.UnreadCount > 0;
            if (rule.Muted != null) ok = ok && chat.Muted == rule.Muted;
            return ok;
        });
        return SortChats(filtered);
    }

    private string PreviewFor(ChatItem chat)
    {
        var body = (chat.LastMessage ?? "").Trim();
        if (body.Length > 0) return body;
        return chat.LastMessageKind switch
        {
            "photo" => _t.PreviewPhoto,
            "voice" => _t.PreviewVoice,
            "video" or "video_note" => _t.PreviewVideo,
            "audio" => _t.PreviewAudio,
            "document" => _t.PreviewDocument,
            "sticker" => _t.PreviewSticker,
            "poll" => _t.PreviewPoll,
            _ => chat.LastMessageAt == null ? _t.NoMessages : _t.PreviewPhoto,
        };
    }

    private string FormatChatTime(long? ms)
    {
        if (ms == null) return "";
        var dt = DateTimeOffset.FromUnixTimeMilliseconds(ms.Value).ToLocalTime();
        var now = DateTimeOffset.Now;
        var sameYear = dt.Year == now.Year;
        var dayDiff = now.Date.DayOfYear - dt.Date.DayOfYear;
        if (!sameYear) return dt.ToString("MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
        if (dayDiff == 0) return dt.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
        if (dayDiff == 1) return _t.Yesterday;
        if (dayDiff is >= 2 and <= 6) return dt.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture);
        return dt.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture);
    }

    private string FormatStoryAge(long ms)
    {
        if (ms <= 0) return "";
        var minutes = Math.Max(0, (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - ms) / 60000);
        if (minutes < 1) return _t.Now;
        if (minutes < 60) return minutes + "m";
        if (minutes < 1440) return (minutes / 60) + "h";
        return (minutes / 1440) + "d";
    }

    private (StoryGroup? Own, List<StoryGroup> Others) BuildStoryGroups()
    {
        var mine = _stories.Where(s => s.Mine).OrderByDescending(s => s.CreatedAt).ToList();
        StoryGroup? own = null;
        if (mine.Count > 0)
        {
            own = new StoryGroup
            {
                UserId = _me?.Id ?? mine[0].UserId,
                Name = !string.IsNullOrWhiteSpace(_me?.DisplayName) ? _me!.DisplayName! :
                    !string.IsNullOrWhiteSpace(_displayName) ? _displayName! : _t.You,
                AvatarUrl = _me?.AvatarUrl ?? mine[0].AvatarUrl,
                Stories = mine,
                IsMine = true,
            };
        }
        var others = _stories.Where(s => !s.Mine)
            .GroupBy(s => s.UserId)
            .Select(g =>
            {
                var sorted = g.OrderByDescending(s => s.CreatedAt).ToList();
                return new StoryGroup
                {
                    UserId = g.Key,
                    Name = !string.IsNullOrWhiteSpace(sorted[0].DisplayName) ? sorted[0].DisplayName! : "User",
                    AvatarUrl = sorted[0].AvatarUrl,
                    Stories = sorted,
                    IsMine = false,
                };
            })
            .ToList();
        return (own, others);
    }

    private static List<ViewerSlide> BuildSlides(StoryGroup group)
    {
        var slides = new List<ViewerSlide>();
        foreach (var story in group.Stories)
        {
            if (story.Items.Count == 0)
            {
                slides.Add(new ViewerSlide { Story = story, Item = null });
            }
            else
            {
                foreach (var item in story.Items) slides.Add(new ViewerSlide { Story = story, Item = item });
            }
        }
        return slides;
    }

    private List<NotifEntry> BuildNotifEntries()
    {
        var entries = new List<NotifEntry>();
        foreach (var chat in _chats.Where(c => c.UnreadCount > 0))
        {
            var (a, b) = chat.Kind switch
            {
                "group" => (Design.C(0xFF4C9CFF), Design.C(0xFF5B4DFF)),
                "channel" => (Design.C(0xFFFF5ED8), Design.C(0xFF8F4DFF)),
                _ => (Design.C(0xFF8F5BFF), Design.C(0xFF5545FF)),
            };
            entries.Add(new NotifEntry
            {
                Id = "chat-" + chat.Id,
                Name = chat.Name,
                Action = chat.UnreadCount + " " + _t.NewMessages,
                Sub = PreviewFor(chat),
                TimeText = FormatChatTime(chat.LastMessageAt),
                SortKey = chat.LastMessageAt ?? chat.UpdatedAt,
                IconData = ChatKindIcon(chat.Kind),
                GradA = a,
                GradB = b,
                Chat = chat,
            });
        }
        foreach (var story in _stories.Where(s => !s.Mine && !s.Viewed))
        {
            entries.Add(new NotifEntry
            {
                Id = "story-" + story.Id,
                Name = !string.IsNullOrWhiteSpace(story.DisplayName) ? story.DisplayName! : "User",
                Action = _t.AddedAStory,
                Sub = !string.IsNullOrWhiteSpace(story.Caption) ? story.Caption : _t.TapToView,
                TimeText = FormatChatTime(story.CreatedAt),
                SortKey = story.CreatedAt,
                IconData = Design.Icons.HeartFill,
                GradA = Design.C(0xFFFF5B9D),
                GradB = Design.C(0xFFC541FF),
                Story = story,
            });
        }
        return entries.OrderByDescending(e => e.SortKey).ToList();
    }

    private List<ChatItem> VisibleChats()
    {
        var activeFolder = _folders.FirstOrDefault(f => f.Id == _activeFolderId);
        var baseChats = _chats.Where(c => _archivedOnly ? c.Archived : !c.Archived).ToList();
        var folderChats = ApplyFolder(baseChats, activeFolder);
        var normalized = _query.Trim().ToLowerInvariant();
        if (normalized.Length == 0) return folderChats;
        return folderChats.Where(c =>
            c.Name.ToLowerInvariant().Contains(normalized) ||
            PreviewFor(c).ToLowerInvariant().Contains(normalized)).ToList();
    }

    // ---------- Render: header ----------

    private void RenderAll()
    {
        RenderTopBar();
        RenderStories();
        RenderFilters();
        RenderChats();
        RenderNav();
        UpdateDetail();
    }

    private void ApplyBrandStatus()
    {
        if (_brandStatusText != null)
        {
            _brandStatusText.Text = _connState switch
            {
                ConnectionState.Offline => _t.Offline,
                ConnectionState.Updating => _t.Updating,
                _ => _t.Connected,
            };
            _brandStatusText.Foreground = Design.Solid(_connState switch
            {
                ConnectionState.Offline => Design.C(0xFFFF5A6E),
                ConnectionState.Updating => Design.C(0xFFB7E86A),
                _ => Design.C(0xFFA98CFF),
            });
        }
        if (_brandLogoIcon != null)
        {
            Brush brush = _connState switch
            {
                ConnectionState.Offline => Design.Solid(Design.C(0xFFFF4D5E)),
                ConnectionState.Updating => _blinkOn
                    ? Design.DiagonalGradient(Design.C(0xFFFFE45C), Design.C(0xFF2FE36C))
                    : Design.DiagonalGradient(Design.C(0xFF2FE36C), Design.C(0xFFFFE45C)),
                _ => Design.DiagonalGradient(Design.Accent1, Design.Accent2),
            };
            _brandLogoIcon.SetBrush(brush);
        }
    }

    private void RenderTopBar()
    {
        _topBarHost.Children.Clear();
        var root = new Grid { Height = 50 };

        var content = new Grid { Opacity = _searching ? 0 : 1, IsHitTestVisible = !_searching };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Brand status above logo + account caret.
        var brand = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var brandRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var brandLogo = new Icon(Design.Icons.Logo, 4.2, 86, 64) { Width = 46, Height = 30, Margin = new Thickness(-3, 0, 0, -4) };
        var statusText = new TextBlock
        {
            Width = 46,
            FontSize = 8.2,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Design.Font(_lang, "semibold"),
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(-3, 0, 0, -2),
            CharacterSpacing = 10,
        };
        _brandLogoIcon = brandLogo;
        _brandStatusText = statusText;
        brand.Children.Add(statusText);
        brandRow.Children.Add(brandLogo);
        brandRow.Children.Add(new TextBlock
        {
            Text = "FChat",
            FontSize = 26,
            FontWeight = FontWeights.Bold,
            FontFamily = Design.Font(_lang, "bold"),
            Foreground = Design.Solid(Design.C(0xFFF7F5FF)),
            CharacterSpacing = -27,
            Margin = new Thickness(3, 0, 0, 4),
            VerticalAlignment = VerticalAlignment.Center,
        });
        var caret = Ic(Design.Icons.CaretDown, 16, _accountMenuOpen ? Design.White : Design.C(0xFFCFCDEA));
        caret.Margin = new Thickness(3, 3, 0, 0);
        caret.RenderTransformOrigin = new Point(0.5, 0.5);
        caret.RenderTransform = new RotateTransform { Angle = _accountMenuOpen ? 180 : 0 };
        brandRow.Children.Add(caret);
        brand.Children.Add(brandRow);
        ApplyBrandStatus();
        var brandHit = new Border
        {
            Background = Design.Solid(Design.C(0x01000000)),
            CornerRadius = new CornerRadius(12),
            Child = brand,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        OnTap(brandHit, () =>
        {
            if (_searching) return;
            _accountMenuOpen = !_accountMenuOpen;
            _moreMenuOpen = false;
            RenderTopBar();
            BuildMenus();
        }, hover: false);
        Grid.SetColumn(brandHit, 0);
        content.Children.Add(brandHit);

        // Right icons.
        var icons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 20,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        icons.Children.Add(TopIconButton(Design.Icons.Search, _t.SearchChats, () =>
        {
            _accountMenuOpen = false;
            _moreMenuOpen = false;
            BuildMenus();
            _searching = true;
            _query = "";
            RenderTopBar();
            RenderChats();
        }));

        var bellHost = new Grid();
        bellHost.Children.Add(TopIconButton(Design.Icons.Bell, _t.Notifications, () =>
        {
            _accountMenuOpen = false;
            _moreMenuOpen = false;
            BuildMenus();
            _searching = false;
            OpenNotifications();
        }));
        if (BuildNotifEntries().Count > 0)
        {
            var dot = new Border
            {
                Width = 7,
                Height = 7,
                CornerRadius = new CornerRadius(4),
                Background = Design.Solid(Design.C(0xFFFF5D8F)),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 3, 0),
                IsHitTestVisible = false,
            };
            bellHost.Children.Add(dot);
        }
        icons.Children.Add(bellHost);

        icons.Children.Add(TopIconButton(Design.Icons.Dots, _t.More, () =>
        {
            if (_searching) return;
            _moreMenuOpen = !_moreMenuOpen;
            _accountMenuOpen = false;
            RenderTopBar();
            BuildMenus();
        }));
        Grid.SetColumn(icons, 1);
        content.Children.Add(icons);
        root.Children.Add(content);

        if (_searching)
        {
            // Expanding glass search bar.
            var bar = new Border
            {
                Height = 40,
                CornerRadius = new CornerRadius(20),
                Background = ChatColors.Vertical(Design.C(0xF71A203C), Design.C(0xF70F1428)),
                BorderBrush = Design.Solid(Design.C(0x738C78FF)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 0, 7, 0),
                RenderTransformOrigin = new Point(1, 0.5),
                VerticalAlignment = VerticalAlignment.Center,
            };
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnSpacing = 8;

            var searchIcon = Ic(Design.Icons.Search, 17, Design.C(0xFFB5B5D4));
            Grid.SetColumn(searchIcon, 0);
            row.Children.Add(searchIcon);

            var inputHost = new Grid { VerticalAlignment = VerticalAlignment.Center };
            var searchPlaceholder = new TextBlock
            {
                Text = _t.SearchChats,
                Foreground = Design.Solid(Design.C(0xFF8E90B2)),
                FontSize = 13.4,
                FontFamily = Design.Font(_lang, "regular"),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Visibility = _query.Length == 0 ? Visibility.Visible : Visibility.Collapsed,
            };
            inputHost.Children.Add(searchPlaceholder);
            var box = new TextBox
            {
                Text = _query,
                BorderThickness = new Thickness(0),
                Background = Design.Solid(Design.C(0x00000000)),
                Foreground = Design.Solid(Design.C(0xFFECEBFF)),
                FontSize = 13.4,
                FontFamily = Design.Font(_lang, "regular"),
                Padding = new Thickness(0),
                MinHeight = 0,
                MinWidth = 0,
                VerticalAlignment = VerticalAlignment.Center,
                UseSystemFocusVisuals = false,
            };
            foreach (var key in new[] { "Background", "BackgroundPointerOver", "BackgroundFocused", "BackgroundDisabled" })
                box.Resources["TextControl" + key] = Design.Solid(Design.C(0x00000000));
            foreach (var key in new[] { "BorderBrush", "BorderBrushPointerOver", "BorderBrushFocused", "BorderBrushDisabled" })
                box.Resources["TextControl" + key] = Design.Solid(Design.C(0x00000000));
            box.Resources["TextControlBorderThemeThickness"] = new Thickness(0);
            box.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
            box.TextChanged += (_, _) =>
            {
                _query = box.Text ?? "";
                searchPlaceholder.Visibility = _query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                RenderChats();
            };
            inputHost.Children.Add(box);
            Grid.SetColumn(inputHost, 1);
            row.Children.Add(inputHost);

            var clear = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = Design.Solid(Design.C(0x298278DC)),
                Child = Ic(Design.Icons.Close, 13, Design.C(0xFFD9D6F6)),
            };
            OnTap(clear, () =>
            {
                _searching = false;
                _query = "";
                RenderTopBar();
                RenderChats();
            });
            Grid.SetColumn(clear, 2);
            row.Children.Add(clear);

            bar.Child = row;
            root.Children.Add(bar);

            var tr = new CompositeTransform { ScaleX = 0.06, ScaleY = 1 };
            bar.RenderTransform = tr;
            bar.Opacity = 0;
            var sb = new Storyboard();
            AddAnim(sb, bar, "Opacity", 0, 1, 150);
            AddAnim(sb, tr, "ScaleX", 0.06, 1, 320);
            sb.Begin();

            DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    box.Focus(FocusState.Programmatic);
                }
                catch
                {
                    // Focus is optional.
                }
            });
        }

        _topBarHost.Children.Add(root);
    }

    private Border TopIconButton(string iconData, string label, Action onClick)
    {
        var b = new Border
        {
            Width = 28,
            Height = 32,
            CornerRadius = new CornerRadius(10),
            Background = Design.Solid(Design.C(0x01000000)),
            Child = Ic(iconData, 22, Design.C(0xFFD8D6EE)),
        };
        ToolTipService.SetToolTip(b, label);
        OnTap(b, onClick, hover: false);
        return b;
    }

    // ---------- Render: stories ----------

    private void RenderStories()
    {
        _storyStack.Children.Clear();
        var (own, others) = BuildStoryGroups();

        _storyStack.Children.Add(StoryTile(_t.YourStory, own?.AvatarUrl, true, () =>
        {
            if (own != null) OpenStory(own);
            else ShowToast(_t.StoryAddLater);
        }));
        foreach (var group in others)
        {
            var g = group;
            _storyStack.Children.Add(StoryTile(g.Name, g.AvatarUrl, false, () => OpenStory(g)));
        }
    }

    private FrameworkElement StoryTile(string name, string? avatarUrl, bool showAdd, Action onClick)
    {
        var col = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Width = 73.6,
            HorizontalAlignment = HorizontalAlignment.Center,
            Padding = new Thickness(0, 2, 0, 0),
        };
        var avatarHost = new Grid { Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Center };
        avatarHost.Children.Add(StoryRingAvatar(name, avatarUrl, 48));
        if (showAdd)
        {
            var add = new Border
            {
                Width = 17,
                Height = 17,
                CornerRadius = new CornerRadius(9),
                Background = Gradient(Design.C(0xFFA14FFF), Design.C(0xFF6446FF)),
                BorderBrush = Design.Solid(Design.C(0xFF070B19)),
                BorderThickness = new Thickness(2),
                Child = Ic(Design.Icons.Plus, 9, Design.White),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -1, -1),
            };
            avatarHost.Children.Add(add);
        }
        col.Children.Add(avatarHost);
        col.Children.Add(new TextBlock
        {
            Text = name,
            Foreground = Design.Solid(Design.C(0xFFCBC9E2)),
            FontSize = 11.2,
            FontFamily = Design.Font(_lang, "regular"),
            MaxLines = 1,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center,
            Width = 70,
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        OnTap(col, onClick);
        return col;
    }

    // ---------- Render: filters ----------

    private void RenderFilters()
    {
        _filterStack.Children.Clear();
        _filterStack.Children.Add(FilterPill(_t.All, Design.Icons.FilterGrid, _activeFolderId == null, null, () =>
        {
            _activeFolderId = null;
            _archivedOnly = false;
            RenderFilters();
            RenderChats();
        }, null));
        foreach (var folder in _folders)
        {
            var f = folder;
            var unread = 0;
            if (f.IncludeRule?.Unread == true)
                unread = _chats.Where(c => !c.Archived).Sum(c => c.UnreadCount);
            var badge = unread > 0 ? unread.ToString() : null;
            _filterStack.Children.Add(FilterPill(
                FolderDisplayName(f),
                FolderIconData(f.Icon),
                _activeFolderId == f.Id,
                badge,
                () =>
                {
                    _activeFolderId = f.Id;
                    _archivedOnly = false;
                    RenderFilters();
                    RenderChats();
                },
                () => OpenFolderSheet(f)));
        }
    }

    private FrameworkElement FilterPill(string label, string iconData, bool selected, string? badge, Action onClick, Action? onLong)
    {
        var shape = selected
            ? ChatColors.Linear3(Design.C(0xFF934BFF), Design.C(0xFF7444FF), Design.C(0xFF5B45FF))
            : (Brush)Design.Solid(Design.C(0xAD14192E));
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 3,
            VerticalAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
        };
        row.Children.Add(Ic(iconData, 12, selected ? Design.White : Design.C(0xFFDCDAF0)));
        row.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = Design.Solid(selected ? Design.White : Design.C(0xFFDCDAF0)),
            FontSize = 11.5,
            FontWeight = FontWeights.Medium,
            FontFamily = Design.Font(_lang, "medium"),
            MaxLines = 1,
            VerticalAlignment = VerticalAlignment.Center,
        });
        if (badge != null) row.Children.Add(SmallBadge(badge, 15, 9));
        var pill = new Border
        {
            Height = 31,
            CornerRadius = new CornerRadius(16),
            Background = shape,
            BorderBrush = Design.Solid(selected ? Design.C(0x8CA474FF) : Design.C(0x615E5E94)),
            BorderThickness = new Thickness(1),
            Child = row,
        };
        OnTap(pill, onClick, onLong, onLong);
        return pill;
    }

    // ---------- Render: chats ----------

    private void RenderChats()
    {
        _listHost.Children.Clear();
        if (_loading && _chats.Count == 0)
        {
            var busy = new BusySpinner { Width = 28, Height = 28, IsActive = true, HorizontalAlignment = HorizontalAlignment.Center };
            busy.SetBrush(Design.Solid(ChatColors.Accent));
            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 10,
            };
            stack.Children.Add(busy);
            stack.Children.Add(Txt(_t.Loading, 13, "regular", ChatColors.Faint, align: TextAlignment.Center));
            _listHost.Children.Add(stack);
            return;
        }
        if (_error != null && _chats.Count == 0)
        {
            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 12,
                MaxWidth = 300,
            };
            var message = Txt(_error ?? _t.LoadFailed, 13, "regular", ChatColors.Faint, wrap: true, align: TextAlignment.Center);
            stack.Children.Add(message);
            var retry = new Border
            {
                Height = 40,
                CornerRadius = new CornerRadius(14),
                Background = ChatColors.Linear(Design.C(0xFF8B5CF6), Design.C(0xFF3B82F6)),
                Padding = new Thickness(18, 0, 18, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock
                {
                    Text = _t.Retry,
                    Foreground = Design.Solid(Design.White),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    FontFamily = Design.Font(_lang, "semibold"),
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            OnTap(retry, () => _ = LoadDataAsync(true));
            stack.Children.Add(retry);
            _listHost.Children.Add(stack);
            return;
        }

        var visible = VisibleChats();
        if (visible.Count == 0)
        {
            var empty = Txt(_t.NoChats, 13, "regular", ChatColors.Faint, align: TextAlignment.Center);
            empty.HorizontalAlignment = HorizontalAlignment.Center;
            empty.VerticalAlignment = VerticalAlignment.Top;
            empty.Margin = new Thickness(24, 44, 24, 0);
            _listHost.Children.Add(empty);
            return;
        }

        var oldOffset = _listScroll.VerticalOffset;
        _chatStack.Children.Clear();
        var normalized = _query.Trim();
        for (var i = 0; i < visible.Count; i++)
        {
            var chat = visible[i];
            var selected = i == 0 && normalized.Length == 0;
            _chatStack.Children.Add(ChatCard(chat, selected));
        }
        if (_listScroll.Parent == null) _listHost.Children.Add(_listScroll);
        if (oldOffset > 0)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    _listScroll.ChangeView(null, oldOffset, null, true);
                }
                catch
                {
                    // Scroll restore is optional.
                }
            });
        }
    }

    private FrameworkElement ChatCard(ChatItem chat, bool selected)
    {
        var height = selected ? 64.0 : 62.0;
        var bg = selected
            ? ChatColors.Linear3(Design.C(0x9E613CB0), Design.C(0x6B42378A), Design.C(0x8020244E))
            : ChatColors.Linear3(Design.C(0x9E22284A), Design.C(0x75141932), Design.C(0x800E1226));
        var card = new Border
        {
            Height = height,
            CornerRadius = new CornerRadius(16),
            Background = bg,
            BorderBrush = Design.Solid(selected ? Design.C(0x59A07CFF) : Design.C(0x12FFFFFF)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 0, 12, 0),
        };

        var grid = new Grid { VerticalAlignment = VerticalAlignment.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnSpacing = 12;

        // Avatar with online dot.
        var avatarHost = new Grid { Width = 48, Height = 48, VerticalAlignment = VerticalAlignment.Center };
        avatarHost.Children.Add(ChatAvatarVisual(chat, 48));
        var lastSeen = chat.Peer?.LastSeenAt;
        if (lastSeen != null && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - lastSeen.Value < 120000)
        {
            avatarHost.Children.Add(new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(6),
                Background = Design.Solid(ChatColors.Green),
                BorderBrush = Design.Solid(Design.C(0xFF17152F)),
                BorderThickness = new Thickness(2.4),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 1, 2),
            });
        }
        Grid.SetColumn(avatarHost, 0);
        grid.Children.Add(avatarHost);

        // Name + preview.
        var middle = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new Grid();
        nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nameRow.ColumnSpacing = 6;
        var nameText = new TextBlock
        {
            Text = chat.Name,
            Foreground = Design.Solid(ChatColors.Text),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Design.Font(_lang, "semibold"),
            CharacterSpacing = -10,
            MaxLines = 1,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(nameText, 0);
        nameRow.Children.Add(nameText);
        if (chat.Pinned)
        {
            var pin = Ic(Design.Icons.Pin, 14, Design.C(0xFFA9A4D2));
            pin.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(pin, 1);
            nameRow.Children.Add(pin);
        }
        if (chat.Muted)
        {
            var off = Ic(Design.Icons.BellOff, 13, Design.C(0xFF8E8FB2));
            off.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(off, 2);
            nameRow.Children.Add(off);
        }
        middle.Children.Add(nameRow);

        var previewRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 1, 0, 0) };
        if (chat.LastMessageKind == "voice")
        {
            var mic = Ic(Design.Icons.Mic, 13, Design.C(0xFFB9B4E6));
            mic.VerticalAlignment = VerticalAlignment.Center;
            previewRow.Children.Add(mic);
        }
        var preview = new TextBlock
        {
            Text = PreviewFor(chat),
            Foreground = Design.Solid(ChatColors.Preview),
            FontSize = 13,
            FontFamily = Design.Font(_lang, "regular"),
            MaxLines = 1,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        previewRow.Children.Add(preview);
        middle.Children.Add(previewRow);
        Grid.SetColumn(middle, 1);
        grid.Children.Add(middle);

        // Time + unread.
        var right = new Grid { Height = 39, VerticalAlignment = VerticalAlignment.Center };
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var time = new TextBlock
        {
            Text = FormatChatTime(chat.LastMessageAt),
            Foreground = Design.Solid(ChatColors.Time),
            FontSize = 12,
            FontFamily = Design.Font(_lang, "regular"),
            MaxLines = 1,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Grid.SetRow(time, 0);
        right.Children.Add(time);
        FrameworkElement? status = null;
        if (chat.UnreadCount > 0)
        {
            status = SmallBadge(chat.UnreadCount > 99 ? "99+" : chat.UnreadCount.ToString(), 20, 10.5);
            status.HorizontalAlignment = HorizontalAlignment.Right;
            status.VerticalAlignment = VerticalAlignment.Bottom;
        }
        else if (chat.Kind == "direct" && chat.Peer?.LastReadAt != null && chat.LastMessageAt != null && chat.Peer.LastReadAt >= chat.LastMessageAt)
        {
            var read = Ic(Design.Icons.CheckDouble, 16, Design.C(0xFF3D9CFF));
            read.HorizontalAlignment = HorizontalAlignment.Right;
            read.VerticalAlignment = VerticalAlignment.Bottom;
            status = read;
        }
        if (status != null)
        {
            Grid.SetRow(status, 1);
            right.Children.Add(status);
        }
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);

        card.Child = grid;
        OnTap(card, () => SelectChat(chat), () => OpenChatSheet(chat), () => OpenChatSheet(chat));
        return card;
    }

    // ---------- Render: bottom nav ----------

    private void BuildNav()
    {
        var panel = new Border
        {
            Height = 92,
            Background = ChatColors.Vertical(Design.C(0xFF0A1024), Design.C(0xFF090B1C)),
        };
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var line = new Border { Height = 1, Background = Design.Solid(Design.C(0x141280BE)), VerticalAlignment = VerticalAlignment.Top };
        Grid.SetRow(line, 0);
        grid.Children.Add(line);

        var columns = new Grid { Margin = new Thickness(4, 10, 4, 0) };
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var chats = NavItem(_t.NavChats, Design.Icons.ChatFill, true, () => { });
        var discover = NavItem(_t.NavDiscover, Design.Icons.Compass, false, () => ShowToast(_t.DiscoverLater));
        var calls = NavItem(_t.NavCalls, Design.Icons.Call, false, () => ShowToast(_t.CallsLater));
        var settings = NavItem(_t.NavSettings, Design.Icons.Settings, false, () => ShowToast(_t.SettingsLater));
        Grid.SetColumn(chats, 0);
        Grid.SetColumn(discover, 1);
        Grid.SetColumn(calls, 3);
        Grid.SetColumn(settings, 4);
        columns.Children.Add(chats);
        columns.Children.Add(discover);
        columns.Children.Add(calls);
        columns.Children.Add(settings);

        // Center plus button.
        var plusWrap = new Grid { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center };
        var outer = new Border
        {
            Width = 68,
            Height = 68,
            CornerRadius = new CornerRadius(34),
            Background = Design.Solid(Design.C(0xFF090D1F)),
            Margin = new Thickness(0, -26, 0, 0),
            VerticalAlignment = VerticalAlignment.Top,
        };
        var inner = new Border
        {
            Width = 58,
            Height = 58,
            CornerRadius = new CornerRadius(29),
            Background = ChatColors.Linear3(Design.C(0xFFAD63FF), Design.C(0xFF8549FF), Design.C(0xFF5C3DFF)),
            Child = Ic(Design.Icons.Plus, 26, Design.White),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        OnTap(inner, () => ShowToast(_t.ComposerLater));
        outer.Child = inner;
        plusWrap.Children.Add(outer);
        Grid.SetColumn(plusWrap, 2);
        columns.Children.Add(plusWrap);

        Grid.SetRow(columns, 1);
        grid.Children.Add(columns);
        panel.Child = grid;
        _navHost.Children.Clear();
        _navHost.Children.Add(panel);
    }

    private FrameworkElement NavItem(string label, string iconData, bool active, Action onClick)
    {
        var col = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
        var iconHost = new Grid { Width = 30, Height = 29, HorizontalAlignment = HorizontalAlignment.Center };
        iconHost.Children.Add(Ic(iconData, 26, active ? Design.C(0xFF8D5CFF) : ChatColors.NavText));
        col.Children.Add(iconHost);
        col.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = Design.Solid(active ? Design.C(0xFF8D5CFF) : ChatColors.NavText),
            FontSize = 11,
            FontWeight = active ? FontWeights.Medium : FontWeights.Normal,
            FontFamily = Design.Font(_lang, active ? "medium" : "regular"),
            MaxLines = 1,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 5, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        OnTap(col, onClick, hover: false);

        if (active)
        {
            var badgeText = new TextBlock
            {
                Foreground = Design.Solid(Design.White),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                FontFamily = Design.Font(_lang, "bold"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            _navBadgeText = badgeText;
            _navBadge = new Border
            {
                Height = 18,
                MinWidth = 18,
                CornerRadius = new CornerRadius(999),
                Background = ChatColors.Linear(Design.C(0xFFA24CFF), Design.C(0xFF7A43FF)),
                Padding = new Thickness(5, 0, 5, 0),
                Child = badgeText,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -5, -8, 0),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
            };
            iconHost.Children.Add(_navBadge);
        }
        return col;
    }

    private void RenderNav()
    {
        if (_navBadge == null || _navBadgeText == null) return;
        var total = _chats.Where(c => !c.Archived).Sum(c => c.UnreadCount);
        if (total > 0)
        {
            _navBadgeText.Text = total > 99 ? "99+" : total.ToString();
            _navBadge.Visibility = Visibility.Visible;
        }
        else
        {
            _navBadge.Visibility = Visibility.Collapsed;
        }
    }

    // ---------- Render: desktop detail pane ----------

    private void UpdateDetail()
    {
        if (!_desktop) return;
        _detailHost.Children.Clear();
        if (_selectedChat != null && _convRoot != null && _convChatId == _selectedChat.Id)
        {
            if (_convRoot.Parent is Panel oldParent) oldParent.Children.Remove(_convRoot);
            _detailHost.Children.Add(_convRoot);
            RenderConversationHeader();
            return;
        }
        var outer = new Grid { Padding = new Thickness(44, 40, 44, 40) };
        if (_selectedChat == null)
        {
            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 12,
                MaxWidth = 480,
            };
            var logo = new Icon(Design.Icons.Logo, 4.6, 86, 64) { Width = 120, Height = 78, HorizontalAlignment = HorizontalAlignment.Center };
            logo.SetBrush(Design.DiagonalGradient(Design.Accent1, Design.Accent2));
            stack.Children.Add(logo);
            var title = Txt("FChat", 38, "extrabold", ChatColors.Text, spacing: 12, align: TextAlignment.Center);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(title);
            stack.Children.Add(Txt(_t.SelectChatTitle, 22, "semibold", ChatColors.Text, align: TextAlignment.Center));
            var sub = Txt(_t.SelectChatSub, 14, "regular", ChatColors.Preview, wrap: true, align: TextAlignment.Center);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(sub);
            outer.Children.Add(stack);
        }
        else
        {
            var chat = _selectedChat;
            var content = new StackPanel { Orientation = Orientation.Vertical, Spacing = 16 };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            var avatar = ChatAvatarDetails(chat);
            head.Children.Add(avatar);
            var names = new StackPanel { Orientation = Orientation.Vertical, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(Txt(chat.Name, 26, "bold", ChatColors.Text, ellipsis: true));
            names.Children.Add(Txt(PreviewFor(chat), 14, "regular", ChatColors.Preview, ellipsis: true));
            head.Children.Add(names);
            content.Children.Add(head);

            var meta = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            meta.Children.Add(MetaChip(chat.Pinned ? _t.Unpin : _t.Pin, chat.Pinned));
            meta.Children.Add(MetaChip(chat.Muted ? _t.Unmute : _t.Mute, chat.Muted));
            meta.Children.Add(MetaChip(chat.Archived ? _t.Unarchive : _t.Archive, chat.Archived));
            content.Children.Add(meta);

            var info = new StackPanel { Orientation = Orientation.Vertical, Spacing = 8 };
            info.Children.Add(Txt(FormatChatTime(chat.LastMessageAt), 13, "medium", ChatColors.Time));
            info.Children.Add(Txt(_t.OpeningLater, 14, "medium", ChatColors.Accent, wrap: true));
            content.Children.Add(info);

            var card = GlassCard(26, 26, content, 0.3);
            card.VerticalAlignment = VerticalAlignment.Top;
            card.HorizontalAlignment = HorizontalAlignment.Stretch;
            outer.Children.Add(card);
        }
        _detailHost.Children.Add(outer);
    }

    private FrameworkElement ChatAvatarDetails(ChatItem chat)
    {
        return ChatAvatarVisual(chat, 64);
    }

    private FrameworkElement MetaChip(string text, bool active)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(999),
            Background = Design.Solid(Design.C(0xCC14192E)),
            BorderBrush = Design.Solid(active ? Design.C(0x8CA474FF) : Design.C(0x615E5E94)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 6, 12, 6),
            Child = Txt(text, 12, "medium", active ? Design.White : Design.C(0xFFDCDAF0)),
        };
    }

    // ---------- Menus ----------

    private void ToggleAccountMenu()
    {
        _accountMenuOpen = !_accountMenuOpen;
        _moreMenuOpen = false;
        RenderTopBar();
        BuildMenus();
    }

    private void ToggleMoreMenu()
    {
        _moreMenuOpen = !_moreMenuOpen;
        _accountMenuOpen = false;
        RenderTopBar();
        BuildMenus();
    }

    private void CloseMenus()
    {
        if (!_accountMenuOpen && !_moreMenuOpen) return;
        _accountMenuOpen = false;
        _moreMenuOpen = false;
        RenderTopBar();
        BuildMenus();
    }

    private void BuildMenus()
    {
        _menuLayer.Children.Clear();
        if (!_accountMenuOpen && !_moreMenuOpen)
        {
            _menuLayer.Visibility = Visibility.Collapsed;
            return;
        }
        _menuLayer.Visibility = Visibility.Visible;

        var scrim = new Grid { Background = Design.Solid(Design.C(0x01000000)) };
        OnTap(scrim, CloseMenus, hover: false);
        _menuLayer.Children.Add(scrim);

        if (_accountMenuOpen)
        {
            var card = BuildAccountMenuCard();
            card.HorizontalAlignment = HorizontalAlignment.Left;
            card.VerticalAlignment = VerticalAlignment.Top;
            card.Margin = new Thickness(16, 64, 0, 0);
            card.RenderTransformOrigin = new Point(0, 0);
            var tr = new CompositeTransform();
            card.RenderTransform = tr;
            _menuLayer.Children.Add(card);
            AnimateIn(card, tr, 0.92, -8);
        }
        if (_moreMenuOpen)
        {
            var card = BuildMoreMenuCard();
            card.HorizontalAlignment = HorizontalAlignment.Right;
            card.VerticalAlignment = VerticalAlignment.Top;
            card.Margin = new Thickness(0, 64, 14, 0);
            card.RenderTransformOrigin = new Point(1, 0);
            var tr = new CompositeTransform();
            card.RenderTransform = tr;
            _menuLayer.Children.Add(card);
            AnimateIn(card, tr, 0.88, -8);
        }
    }

    private Border BuildAccountMenuCard()
    {
        var name = !string.IsNullOrWhiteSpace(_me?.DisplayName) ? _me!.DisplayName! :
            !string.IsNullOrWhiteSpace(_displayName) ? _displayName! : "FChat";
        var handle = !string.IsNullOrWhiteSpace(_me?.Username) ? "@" + _me!.Username :
            (_me?.Email ?? _email ?? "");
        var col = new StackPanel { Orientation = Orientation.Vertical, Width = 240 };

        col.Children.Add(new TextBlock
        {
            Text = _t.Accounts.ToUpperInvariant(),
            Foreground = Design.Solid(ChatColors.Faint),
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Design.Font(_lang, "semibold"),
            CharacterSpacing = 50,
            Margin = new Thickness(10, 4, 0, 7),
        });

        var current = new Grid { Padding = new Thickness(9, 8, 9, 8), ColumnSpacing = 10 };
        current.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        current.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        current.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var avatar = AvatarCircle(name, _me?.AvatarUrl, 36, 13);
        Grid.SetColumn(avatar, 0);
        current.Children.Add(avatar);
        var labels = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(Txt(name, 13.5, "semibold", Design.C(0xFFF3F1FF), ellipsis: true));
        labels.Children.Add(Txt(handle, 11.5, "regular", Design.C(0xFF9798BA), ellipsis: true));
        Grid.SetColumn(labels, 1);
        current.Children.Add(labels);
        var check = Ic(Design.Icons.Check, 18, Design.C(0xFFA98CFF));
        Grid.SetColumn(check, 2);
        current.Children.Add(check);
        var currentRow = new Border
        {
            CornerRadius = new CornerRadius(13),
            Background = Gradient(Design.C(0x578448FF), Design.C(0x384A3EB2)),
            BorderBrush = Design.Solid(Design.C(0x3DA080FF)),
            BorderThickness = new Thickness(1),
            Child = current,
        };
        OnTap(currentRow, CloseMenus);
        col.Children.Add(currentRow);

        var activeEmail = _me?.Email ?? _email ?? "";
        foreach (var account in _store.Accounts)
        {
            if (!string.IsNullOrEmpty(activeEmail) && account.Email.Equals(activeEmail, StringComparison.OrdinalIgnoreCase))
                continue;
            var accountName = !string.IsNullOrWhiteSpace(account.DisplayName) ? account.DisplayName! :
                (!string.IsNullOrWhiteSpace(account.Email) ? account.Email : "FChat");
            var other = new Grid { Padding = new Thickness(9, 7, 9, 7), ColumnSpacing = 10, Margin = new Thickness(0, 4, 0, 0) };
            other.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            other.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var otherAvatar = AvatarCircle(accountName, null, 32, 12);
            Grid.SetColumn(otherAvatar, 0);
            other.Children.Add(otherAvatar);
            var otherLabels = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
            otherLabels.Children.Add(Txt(accountName, 12.5, "medium", Design.C(0xFFE9E7FA), ellipsis: true));
            if (!string.IsNullOrWhiteSpace(account.Email) && account.Email != accountName)
                otherLabels.Children.Add(Txt(account.Email, 10.5, "regular", Design.C(0xFF9798BA), ellipsis: true));
            Grid.SetColumn(otherLabels, 1);
            other.Children.Add(otherLabels);
            var otherHit = new Border { CornerRadius = new CornerRadius(12), Child = other };
            var switchEmail = account.Email;
            OnTap(otherHit, () =>
            {
                CloseMenus();
                _onSwitchAccount(switchEmail);
            });
            col.Children.Add(otherHit);
        }

        var addRow = new Grid { Padding = new Thickness(9, 10, 9, 8), ColumnSpacing = 10, Margin = new Thickness(0, 6, 0, 0) };
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var plusCircle = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            BorderBrush = Design.Solid(Design.C(0x8CAA96FF)),
            BorderThickness = new Thickness(1),
            Child = Ic(Design.Icons.Plus, 15, Design.C(0xFFB9A4FF)),
        };
        Grid.SetColumn(plusCircle, 0);
        addRow.Children.Add(plusCircle);
        var addLabel = Txt(_t.AddAccount, 13, "medium", Design.C(0xFFD9D6F6));
        addLabel.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(addLabel, 1);
        addRow.Children.Add(addLabel);
        var addHit = new Border { CornerRadius = new CornerRadius(12), Child = addRow };
        OnTap(addHit, () =>
        {
            _accountMenuOpen = false;
            BuildMenus();
            _onAddAccount();
        });
        col.Children.Add(addHit);

        return GlassCard(20, 8, col, 0.3);
    }

    private Border BuildMoreMenuCard()
    {
        var col = new StackPanel { Orientation = Orientation.Vertical, Width = 214 };
        col.Children.Add(MoreMenuRow(Design.Icons.FolderGroup, _t.NewGroup, null, false, false, () =>
        {
            CloseMenus();
            OpenDialog("newGroup", null, null);
        }));
        col.Children.Add(MoreMenuRow(Design.Icons.FolderChannel, _t.NewChannel, null, false, false, () =>
        {
            CloseMenus();
            OpenDialog("newChannel", null, null);
        }));
        col.Children.Add(MoreMenuRow(Design.Icons.FolderPlus, _t.NewFolder, null, false, false, () =>
        {
            CloseMenus();
            OpenDialog("newFolder", null, null);
        }));
        col.Children.Add(LineDivider());
        var archivedCount = _chats.Count(c => c.Archived);
        col.Children.Add(MoreMenuRow(Design.Icons.Archive, _archivedOnly ? _t.BackToChats : _t.ArchivedChats,
            !_archivedOnly && archivedCount > 0 ? archivedCount.ToString() : null, _archivedOnly, false, () =>
            {
                CloseMenus();
                _archivedOnly = !_archivedOnly;
                _activeFolderId = null;
                _query = "";
                RenderFilters();
                RenderChats();
            }));
        col.Children.Add(MoreMenuRow(Design.Icons.CheckDouble, _t.MarkAllRead, null, false, false, () =>
        {
            CloseMenus();
            ClearAllNotificationsAsync();
        }));
        col.Children.Add(MoreMenuRow(Design.Icons.Refresh, _t.Refresh, null, false, false, () =>
        {
            CloseMenus();
            _ = LoadDataAsync(true);
        }));
        col.Children.Add(LineDivider());
        col.Children.Add(MoreMenuRow(Design.Icons.Logout, _t.SignOut, null, false, true, () =>
        {
            CloseMenus();
            _onSignOut();
        }));
        return GlassCard(20, 6, col, 0.3);
    }

    private FrameworkElement MoreMenuRow(string iconData, string label, string? trailing, bool highlight, bool danger, Action onClick)
    {
        var grid = new Grid { Padding = new Thickness(10, 11, 10, 11), ColumnSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = Ic(iconData, 18, danger ? ChatColors.Danger : highlight ? Design.C(0xFFB99BFF) : Design.C(0xFFC9C6EA), 1.9);
        Grid.SetColumn(icon, 0);
        grid.Children.Add(icon);
        var text = Txt(label, 13.5, "medium", danger ? ChatColors.Danger : Design.C(0xFFE6E3FB), ellipsis: true);
        text.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        if (trailing != null)
        {
            var tr = Txt(trailing, 11, "regular", ChatColors.Faint);
            tr.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(tr, 2);
            grid.Children.Add(tr);
        }
        var row = new Border { CornerRadius = new CornerRadius(12), Child = grid };
        OnTap(row, onClick);
        return row;
    }

    // ---------- Long press sheet ----------

    private void OpenChatSheet(ChatItem chat)
    {
        _accountMenuOpen = false;
        _moreMenuOpen = false;
        BuildMenus();
        _sheetChat = chat;
        _sheetFolder = null;
        _sheetOpen = true;
        BuildSheet();
    }

    private void OpenFolderSheet(ChatFolder folder)
    {
        _accountMenuOpen = false;
        _moreMenuOpen = false;
        BuildMenus();
        _sheetFolder = folder;
        _sheetChat = null;
        _sheetOpen = true;
        BuildSheet();
    }

    private void CloseSheet()
    {
        if (!_sheetOpen) return;
        _sheetOpen = false;
        _sheetLayer.Visibility = Visibility.Collapsed;
        _sheetLayer.Children.Clear();
        _sheetChat = null;
        _sheetFolder = null;
    }

    private sealed class SheetAction
    {
        public string Title { get; set; } = "";
        public string IconData { get; set; } = "";
        public bool Danger { get; set; }
        public Action? Run { get; set; }
    }

    private void BuildSheet()
    {
        _sheetLayer.Children.Clear();
        if (!_sheetOpen) return;
        _sheetLayer.Visibility = Visibility.Visible;

        var scrim = new Grid { Background = Design.Solid(Design.C(0x01000000)) };
        OnTap(scrim, CloseSheet, hover: false);
        _sheetLayer.Children.Add(scrim);

        FrameworkElement? header = null;
        var actions = new List<SheetAction>();

        var chat = _sheetChat;
        var folder = _sheetFolder;
        if (chat != null)
        {
            header = SheetHeader(ChatAvatarVisual(chat, 40), chat.Name, PreviewFor(chat));
            actions.Add(new SheetAction { Title = chat.Pinned ? _t.Unpin : _t.Pin, IconData = Design.Icons.Pin, Run = () => TogglePinAsync(chat) });
            actions.Add(new SheetAction { Title = chat.Muted ? _t.Unmute : _t.Mute, IconData = chat.Muted ? Design.Icons.Bell : Design.Icons.BellOff, Run = () => ToggleMuteAsync(chat) });
            actions.Add(new SheetAction { Title = chat.UnreadCount > 0 ? _t.MarkRead : _t.MarkUnread, IconData = Design.Icons.CheckDouble, Run = () => ToggleReadAsync(chat) });
            actions.Add(new SheetAction { Title = chat.Archived ? _t.Unarchive : _t.Archive, IconData = Design.Icons.Archive, Run = () => ToggleArchiveAsync(chat) });
            if (chat.Kind == "group" || chat.Kind == "channel")
            {
                if (chat.IsOwner)
                {
                    actions.Add(new SheetAction
                    {
                        Title = _t.DeleteChat,
                        IconData = Design.Icons.Trash,
                        Danger = true,
                        Run = () => OpenDialog("deleteChat", null, chat),
                    });
                }
                else
                {
                    actions.Add(new SheetAction
                    {
                        Title = _t.LeaveChat,
                        IconData = Design.Icons.Logout,
                        Danger = true,
                        Run = () => OpenDialog("leaveChat", null, chat),
                    });
                }
            }
        }
        else if (folder != null)
        {
            var count = ApplyFolder(_chats.Where(c => !c.Archived).ToList(), folder).Count;
            header = SheetHeader(FolderIconTile(folder.Icon, 40), FolderDisplayName(folder), FolderRuleLabel(folder) + " \u00B7 " + count + " " + _t.NavChats);
            actions.Add(new SheetAction { Title = _t.RenameFolder, IconData = Design.Icons.Edit, Run = () => OpenDialog("editFolder", folder, null) });
            actions.Add(new SheetAction
            {
                Title = _t.DeleteFolder,
                IconData = Design.Icons.Trash,
                Danger = true,
                Run = () => OpenDialog("deleteFolder", folder, null),
            });
        }

        if (header == null) return;

        var col = new StackPanel { Orientation = Orientation.Vertical };
        col.Children.Add(header);
        col.Children.Add(new Border { Height = 1, Background = Design.Solid(Design.C(0x14FFFFFF)), Margin = new Thickness(10, 6, 10, 6) });
        foreach (var action in actions)
        {
            var act = action;
            var grid = new Grid { Padding = new Thickness(12, 11, 12, 11), ColumnSpacing = 12 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var icon = Ic(act.IconData, 18, act.Danger ? ChatColors.Danger : Design.C(0xFFCFCBEF), 1.9);
            Grid.SetColumn(icon, 0);
            grid.Children.Add(icon);
            var label = Txt(act.Title, 14, "medium", act.Danger ? ChatColors.Danger : Design.C(0xFFE9E7FB));
            label.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(label, 1);
            grid.Children.Add(label);
            var row = new Border { CornerRadius = new CornerRadius(14), Child = grid };
            OnTap(row, () =>
            {
                CloseSheet();
                act.Run?.Invoke();
            });
            col.Children.Add(row);
        }

        var card = GlassCard(24, 8, col, 0.3);
        card.HorizontalAlignment = HorizontalAlignment.Stretch;
        card.VerticalAlignment = VerticalAlignment.Bottom;
        card.Margin = new Thickness(12, 0, 12, 18);
        card.RenderTransformOrigin = new Point(0.5, 1);
        var tr = new CompositeTransform();
        card.RenderTransform = tr;
        _sheetLayer.Children.Add(card);
        AnimateIn(card, tr, 0.94, 18, 220);
    }

    private FrameworkElement SheetHeader(FrameworkElement icon, string title, string subtitle)
    {
        var grid = new Grid { Padding = new Thickness(12, 10, 12, 8), ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(icon, 0);
        grid.Children.Add(icon);
        var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Txt(title, 15, "semibold", ChatColors.Text, ellipsis: true));
        texts.Children.Add(Txt(subtitle, 12, "regular", ChatColors.Preview, ellipsis: true));
        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);
        return grid;
    }
}
