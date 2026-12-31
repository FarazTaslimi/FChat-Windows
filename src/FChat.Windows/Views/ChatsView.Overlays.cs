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
using Windows.System;
using Windows.UI;
using FontWeight = Windows.UI.Text.FontWeight;

namespace FChat.Windows.Views;

public sealed partial class ChatsView
{
    // Overlay state.
    private CompositeTransform _notifTransform = new();
    private CompositeTransform _viewerTransform = new();
    private Grid? _viewerLikeHost;
    private TextBox? _viewerReplyBox;
    private string _viewerReplyText = "";
    private bool _viewerReplyBusy;
    private readonly List<Grid> _viewerBars = new();

    // Dialog fields.
    private string _dialogName = "";
    private string _dialogVisibility = "private";
    private string _dialogIcon = "folder";
    private string _dialogRule = "direct";

    // ---------- Notifications ----------

    private void OpenNotifications()
    {
        _notifOpen = true;
        BuildNotificationsPanel();
        _notifTransform = new CompositeTransform();
        _notifLayer.RenderTransformOrigin = new Point(0.78, 0.08);
        _notifLayer.RenderTransform = _notifTransform;
        AnimateIn(_notifLayer, _notifTransform, 0.12, 0, 420);
    }

    private void CloseNotifications()
    {
        if (!_notifOpen) return;
        _notifOpen = false;
        AnimateOut(_notifLayer, _notifTransform, 0.12, 0, 180);
    }

    private void BuildNotificationsPanel()
    {
        _notifLayer.Children.Clear();
        var entries = BuildNotifEntries();

        // Soft glow at the top right.
        var glow = new Border
        {
            Width = 360,
            Height = 360,
            CornerRadius = new CornerRadius(180),
            Background = ChatColors.Radial(Design.C(0xFF4A2BB8), Design.C(0x00281A6E)),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -160, -140, 0),
            IsHitTestVisible = false,
        };
        _notifLayer.Children.Add(glow);

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // Header.
        var header = new Grid { Margin = new Thickness(14, 8, 16, 14), ColumnSpacing = 11 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var back = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Background = Design.Solid(Design.C(0x14FFFFFF)),
            BorderBrush = Design.Solid(Design.C(0x1AFFFFFF)),
            BorderThickness = new Thickness(1),
            Child = Ic(Design.Icons.ChevronLeft, 18, Design.C(0xFFECEBFF)),
        };
        ToolTipService.SetToolTip(back, _t.Close);
        OnTap(back, CloseNotifications, hover: false);
        Grid.SetColumn(back, 0);
        header.Children.Add(back);
        var title = Txt(_t.Notifications, 21, "bold", Design.C(0xFFF8F6FF), spacing: -18);
        title.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(title, 1);
        header.Children.Add(title);
        if (entries.Count > 0)
        {
            var mark = new Border
            {
                CornerRadius = new CornerRadius(999),
                Background = Design.Solid(Design.C(0x2E6448DC)),
                BorderBrush = Design.Solid(Design.C(0x479A7EFF)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                Child = Txt(_t.MarkAllRead, 11, "medium", Design.C(0xFFC8B8FF)),
                VerticalAlignment = VerticalAlignment.Center,
            };
            OnTap(mark, ClearAllNotificationsAsync);
            Grid.SetColumn(mark, 2);
            header.Children.Add(mark);
        }
        Grid.SetRow(header, 0);
        grid.Children.Add(header);

        if (entries.Count == 0)
        {
            var empty = Txt(_t.NoNotifications, 13, "regular", ChatColors.Faint, align: TextAlignment.Center);
            empty.HorizontalAlignment = HorizontalAlignment.Center;
            empty.VerticalAlignment = VerticalAlignment.Center;
            empty.Margin = new Thickness(0, 0, 0, 80);
            Grid.SetRow(empty, 1);
            grid.Children.Add(empty);
        }
        else
        {
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            var stack = new StackPanel { Spacing = 9, Margin = new Thickness(14, 2, 14, 34) };
            foreach (var entry in entries) stack.Children.Add(NotifCard(entry));
            scroll.Content = stack;
            Grid.SetRow(scroll, 1);
            grid.Children.Add(scroll);
        }
        _notifLayer.Children.Add(grid);
    }

    private FrameworkElement NotifCard(NotifEntry entry)
    {
        var grid = new Grid { Padding = new Thickness(12, 11, 12, 11), ColumnSpacing = 11 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tile = new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(14),
            Background = Gradient(entry.GradA, entry.GradB),
            Child = Ic(entry.IconData, 20, Design.White),
        };
        Grid.SetColumn(tile, 0);
        grid.Children.Add(tile);

        var texts = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
        var line = new TextBlock
        {
            FontSize = 13,
            FontFamily = Design.Font(_lang, "regular"),
            Foreground = Design.Solid(Design.C(0xFFE9E7FB)),
            MaxLines = 2,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        line.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
        {
            Text = entry.Name,
            FontWeight = FontWeights.SemiBold,
            Foreground = Design.Solid(Design.White),
        });
        line.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = " " + entry.Action });
        texts.Children.Add(line);
        texts.Children.Add(new TextBlock
        {
            Text = entry.Sub,
            Foreground = Design.Solid(Design.C(0xFF9C9CBE)),
            FontSize = 11.5,
            FontFamily = Design.Font(_lang, "regular"),
            MaxLines = 1,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 2, 0, 0),
        });
        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);

        var right = new StackPanel { Orientation = Orientation.Vertical, Spacing = 7, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(Txt(entry.TimeText, 10.5, "medium", Design.C(0xFF9D9DBD)));
        var dot = new Border
        {
            Width = 8,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = Design.Solid(Design.C(0xFF9A6BFF)),
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        right.Children.Add(dot);
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);

        var card = new Border
        {
            CornerRadius = new CornerRadius(17),
            Background = Gradient(Design.C(0x8C4A3094), Design.C(0x75221E4C)),
            BorderBrush = Design.Solid(Design.C(0x4D9674FF)),
            BorderThickness = new Thickness(1),
            Child = grid,
        };
        OnTap(card, () => OnNotifClick(entry));
        return card;
    }

    private void OnNotifClick(NotifEntry entry)
    {
        if (entry.Story != null)
        {
            var story = entry.Story;
            var (_, others) = BuildStoryGroups();
            var group = others.FirstOrDefault(g => g.UserId == story.UserId);
            if (group != null)
            {
                _notifOpen = false;
                _notifLayer.Visibility = Visibility.Collapsed;
                _notifLayer.Children.Clear();
                OpenStory(group);
            }
            else
            {
                MarkStoryViewed(story.Id);
                BuildNotificationsPanel();
            }
        }
        else if (entry.Chat != null)
        {
            var chat = entry.Chat;
            _ = MarkNotifChatReadAsync(chat);
        }
    }

    private async Task MarkNotifChatReadAsync(ChatItem chat)
    {
        try
        {
            await _api.MarkChatReadAsync(_token, chat.Id);
            chat.UnreadCount = 0;
            ShowToast(_t.MarkedRead);
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
        RenderAll();
        if (_notifOpen) BuildNotificationsPanel();
    }

    // ---------- Story viewer ----------

    private void OpenStory(StoryGroup group)
    {
        _accountMenuOpen = false;
        _moreMenuOpen = false;
        BuildMenus();
        if (_notifOpen)
        {
            _notifOpen = false;
            _notifLayer.Visibility = Visibility.Collapsed;
            _notifLayer.Children.Clear();
        }
        if (_searching)
        {
            _searching = false;
            _query = "";
            RenderTopBar();
            RenderChats();
        }
        _viewerGroup = group;
        _viewerSlides = BuildSlides(group);
        _viewerIndex = 0;
        _viewerElapsed = 0;
        _viewerPaused = false;
        _viewerReplyText = "";
        _viewerReplyBusy = false;
        _viewerVisible = true;

        BuildViewerContent();
        _viewerTransform = new CompositeTransform();
        _viewerLayer.RenderTransformOrigin = new Point(0.5, 0.5);
        _viewerLayer.RenderTransform = _viewerTransform;
        var sb = new Storyboard();
        AddAnim(sb, _viewerLayer, "Opacity", 0, 1, 200);
        AddAnim(sb, _viewerTransform, "ScaleX", 1.08, 1, 300);
        AddAnim(sb, _viewerTransform, "ScaleY", 1.08, 1, 300);
        _viewerLayer.Visibility = Visibility.Visible;
        _viewerLayer.Opacity = 0;
        sb.Begin();

        var current = _viewerSlides.Count > 0 ? _viewerSlides[0] : null;
        if (current != null) MarkStoryViewed(current.Story.Id);
        StartStoryTimer();
    }

    private void CloseViewer()
    {
        if (!_viewerVisible) return;
        _viewerVisible = false;
        StopStoryTimer();
        _viewerGroup = null;
        AnimateOut(_viewerLayer, _viewerTransform, 1.04, 0, 180);
    }

    private void StopStoryTimer()
    {
        _storyTimer?.Stop();
        _storyTimer = null;
    }

    private void StartStoryTimer()
    {
        StopStoryTimer();
        _storyTimer = DispatcherQueue.CreateTimer();
        _storyTimer.Interval = TimeSpan.FromMilliseconds(50);
        _storyTimer.IsRepeating = true;
        _storyTimer.Tick += (_, _) =>
        {
            if (!_viewerVisible || _viewerPaused || _viewerSlides.Count == 0) return;
            _viewerElapsed += 50;
            if (_viewerElapsed >= StoryDurationMs)
            {
                AdvanceStory(1);
                return;
            }
            UpdateViewerBars();
        };
        _storyTimer.Start();
    }

    private void AdvanceStory(int direction)
    {
        if (_viewerSlides.Count == 0) return;
        if (direction > 0)
        {
            if (_viewerIndex < _viewerSlides.Count - 1)
            {
                _viewerIndex++;
                _viewerElapsed = 0;
                ShowViewerSlide();
            }
            else
            {
                CloseViewer();
            }
        }
        else
        {
            if (_viewerElapsed > 1500)
            {
                _viewerElapsed = 0;
            }
            else if (_viewerIndex > 0)
            {
                _viewerIndex--;
                _viewerElapsed = 0;
                ShowViewerSlide();
            }
        }
        UpdateViewerBars();
    }

    private void ShowViewerSlide()
    {
        _viewerReplyBusy = false;
        BuildViewerContent();
        if (_viewerIndex >= 0 && _viewerIndex < _viewerSlides.Count)
        {
            MarkStoryViewed(_viewerSlides[_viewerIndex].Story.Id);
        }
        UpdateViewerBars();
    }

    private void UpdateViewerBars()
    {
        for (var i = 0; i < _viewerBars.Count; i++)
        {
            var bar = _viewerBars[i];
            if (bar.ColumnDefinitions.Count < 2) continue;
            double fraction;
            if (i < _viewerIndex) fraction = 1;
            else if (i == _viewerIndex) fraction = Math.Clamp((double)_viewerElapsed / StoryDurationMs, 0, 1);
            else fraction = 0;
            bar.ColumnDefinitions[0].Width = new GridLength(fraction, GridUnitType.Star);
            bar.ColumnDefinitions[1].Width = new GridLength(1 - fraction, GridUnitType.Star);
        }
    }

    private static void StyleFlatBox(TextBox box)
    {
        box.BorderThickness = new Thickness(0);
        box.Background = Design.Solid(Design.C(0x00000000));
        box.Foreground = Design.Solid(Design.C(0xFFECEBFF));
        box.Padding = new Thickness(0);
        box.MinHeight = 0;
        box.MinWidth = 0;
        box.UseSystemFocusVisuals = false;
        foreach (var key in new[] { "Background", "BackgroundPointerOver", "BackgroundFocused", "BackgroundDisabled" })
            box.Resources["TextControl" + key] = Design.Solid(Design.C(0x00000000));
        foreach (var key in new[] { "BorderBrush", "BorderBrushPointerOver", "BorderBrushFocused", "BorderBrushDisabled" })
            box.Resources["TextControl" + key] = Design.Solid(Design.C(0x00000000));
        box.Resources["TextControlBorderThemeThickness"] = new Thickness(0);
        box.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
    }

    private void BuildViewerContent()
    {
        _viewerLayer.Children.Clear();
        _viewerBars.Clear();
        _viewerLikeHost = null;
        _viewerReplyBox = null;
        if (_viewerSlides.Count == 0) return;

        var slide = _viewerSlides[Math.Clamp(_viewerIndex, 0, _viewerSlides.Count - 1)];
        var story = slide.Story;
        var item = slide.Item;
        var storyUrl = item?.Media?.Url;
        var isVideo = item?.Kind == "video" || item?.Media?.Kind == "video";
        var caption = !string.IsNullOrWhiteSpace(item?.Caption) ? item!.Caption : story.Caption;

        // Media area.
        var mediaHost = new Grid();
        if (!string.IsNullOrWhiteSpace(storyUrl) && !isVideo)
        {
            var img = RemoteImage(storyUrl);
            if (img != null)
            {
                mediaHost.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill, Opacity = 0.55, IsHitTestVisible = false });
                mediaHost.Children.Add(new Image { Source = img, Stretch = Stretch.Uniform, IsHitTestVisible = false });
            }
            else
            {
                mediaHost.Children.Add(PlaceholderMedia(Design.Icons.ChatBubble));
            }
        }
        else if (isVideo)
        {
            var play = Ic(Design.Icons.Play, 96, Design.C(0xCCFFFFFF), 1.2);
            play.HorizontalAlignment = HorizontalAlignment.Center;
            play.VerticalAlignment = VerticalAlignment.Center;
            play.IsHitTestVisible = false;
            mediaHost.Children.Add(play);
        }
        else
        {
            mediaHost.Children.Add(PlaceholderMedia(Design.Icons.ChatBubble));
        }
        _viewerLayer.Children.Add(mediaHost);

        // Readability shade.
        var shade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        shade.GradientStops.Add(new GradientStop { Color = Design.C(0xB804060E), Offset = 0 });
        shade.GradientStops.Add(new GradientStop { Color = Design.C(0x1F04060E), Offset = 0.26 });
        shade.GradientStops.Add(new GradientStop { Color = Design.C(0x0004060E), Offset = 0.46 });
        shade.GradientStops.Add(new GradientStop { Color = Design.C(0x2604060E), Offset = 0.68 });
        shade.GradientStops.Add(new GradientStop { Color = Design.C(0xD104060E), Offset = 1 });
        _viewerLayer.Children.Add(new Border { Background = shade, IsHitTestVisible = false });

        // Tap and hold zones.
        var zones = new Grid();
        zones.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        zones.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var leftZone = ViewerZone(-1);
        var rightZone = ViewerZone(1);
        Grid.SetColumn(leftZone, 0);
        Grid.SetColumn(rightZone, 1);
        zones.Children.Add(leftZone);
        zones.Children.Add(rightZone);
        _viewerLayer.Children.Add(zones);

        // Top: progress + author.
        var top = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 0, 0) };
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(12, 0, 12, 0) };
        var barCount = _viewerSlides.Count;
        var barWidth = Math.Max(8.0, (366.0 - 4.0 * (barCount - 1)) / Math.Max(1, barCount));
        foreach (var unused in _viewerSlides)
        {
            var track = new Grid { Width = barWidth, Height = 3, CornerRadius = new CornerRadius(999), Background = Design.Solid(Design.C(0x47FFFFFF)) };
            track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) });
            track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var fill = new Border { Background = Design.Solid(Design.White), CornerRadius = new CornerRadius(999) };
            Grid.SetColumn(fill, 0);
            track.Children.Add(fill);
            _viewerBars.Add(track);
            bars.Children.Add(track);
        }
        top.Children.Add(bars);

        var author = new Grid { Margin = new Thickness(14, 10, 12, 0), ColumnSpacing = 9 };
        author.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        author.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        author.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var group = _viewerGroup ?? new StoryGroup { Name = story.DisplayName ?? "User" };
        var avatar = AvatarCircle(group.Name, group.AvatarUrl, 34, 13);
        avatar.BorderBrush = Design.Solid(Design.C(0xD9FFFFFF));
        avatar.BorderThickness = new Thickness(2);
        Grid.SetColumn(avatar, 0);
        author.Children.Add(avatar);

        var nameStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, VerticalAlignment = VerticalAlignment.Bottom };
        nameStack.Children.Add(Txt(group.Name, 13, "semibold", Design.White, ellipsis: true));
        nameStack.Children.Add(Txt(FormatStoryAge(story.CreatedAt), 11.5, "regular", Design.C(0xADFFFFFF)));
        Grid.SetColumn(nameStack, 1);
        author.Children.Add(nameStack);

        var close = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Background = Design.Solid(Design.C(0x590A0C18)),
            Child = Ic(Design.Icons.Close, 16, Design.White),
        };
        ToolTipService.SetToolTip(close, _t.Close);
        OnTap(close, CloseViewer, hover: false);
        Grid.SetColumn(close, 2);
        author.Children.Add(close);
        top.Children.Add(author);
        _viewerLayer.Children.Add(top);

        // Caption.
        if (!string.IsNullOrWhiteSpace(caption))
        {
            var cap = Txt(caption, 15, "medium", Design.White, wrap: true);
            cap.VerticalAlignment = VerticalAlignment.Bottom;
            cap.HorizontalAlignment = HorizontalAlignment.Left;
            cap.Margin = new Thickness(18, 0, 18, 96);
            cap.IsHitTestVisible = false;
            _viewerLayer.Children.Add(cap);
        }

        // Bottom: reply, like, share.
        var bottom = new Grid
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(14, 0, 14, 24),
            ColumnSpacing = 9,
        };
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var pill = new Border
        {
            Height = 44,
            CornerRadius = new CornerRadius(999),
            Background = Design.Solid(Design.C(0x4D0A0C18)),
            BorderBrush = Design.Solid(Design.C(0x57FFFFFF)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 0, 6, 0),
        };
        var pillGrid = new Grid();
        pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        pillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var inputHost = new Grid { VerticalAlignment = VerticalAlignment.Center };
        var placeholder = new TextBlock
        {
            Text = _t.SendMessage,
            Foreground = Design.Solid(Design.C(0xC7FFFFFF)),
            FontSize = 13,
            FontFamily = Design.Font(_lang, "regular"),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Visibility = _viewerReplyText.Length == 0 ? Visibility.Visible : Visibility.Collapsed,
        };
        inputHost.Children.Add(placeholder);
        var replyBox = new TextBox
        {
            Text = _viewerReplyText,
            FontSize = 13,
            FontFamily = Design.Font(_lang, "regular"),
            VerticalAlignment = VerticalAlignment.Center,
            MaxLength = 500,
        };
        StyleFlatBox(replyBox);
        _viewerReplyBox = replyBox;
        inputHost.Children.Add(replyBox);
        Grid.SetColumn(inputHost, 0);
        pillGrid.Children.Add(inputHost);

        var send = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Background = Gradient(Design.C(0xFF8F5BFF), Design.C(0xFF5545FF)),
            Child = Ic(Design.Icons.Send, 14, Design.White),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = _viewerReplyText.Trim().Length > 0 ? Visibility.Visible : Visibility.Collapsed,
        };
        Grid.SetColumn(send, 1);
        pillGrid.Children.Add(send);
        pill.Child = pillGrid;
        Grid.SetColumn(pill, 0);
        bottom.Children.Add(pill);

        replyBox.TextChanged += (_, _) =>
        {
            _viewerReplyText = replyBox.Text ?? "";
            placeholder.Visibility = _viewerReplyText.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            send.Visibility = _viewerReplyText.Trim().Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        };
        replyBox.KeyDown += (_, e) =>
        {
            if (e.Key != VirtualKey.Enter) return;
            e.Handled = true;
            TrySendViewerReply();
        };
        OnTap(send, TrySendViewerReply, hover: false);

        // Like button.
        _viewerLikeHost = new Grid();
        var like = new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(21),
            Background = Design.Solid(Design.C(0x4D0A0C18)),
            BorderBrush = Design.Solid(Design.C(0x57FFFFFF)),
            BorderThickness = new Thickness(1),
            Child = _viewerLikeHost,
        };
        ToolTipService.SetToolTip(like, _t.LikeStory);
        OnTap(like, () => LikeStoryAsync(story.Id), hover: false);
        Grid.SetColumn(like, 1);
        bottom.Children.Add(like);
        UpdateViewerLike(story.Id);

        // Share button.
        var share = new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(21),
            Background = Design.Solid(Design.C(0x4D0A0C18)),
            BorderBrush = Design.Solid(Design.C(0x57FFFFFF)),
            BorderThickness = new Thickness(1),
            Child = Ic(Design.Icons.Send, 18, Design.White),
        };
        ToolTipService.SetToolTip(share, _t.ShareStory);
        OnTap(share, () => ShowToast(_t.StoryShareLater), hover: false);
        Grid.SetColumn(share, 2);
        bottom.Children.Add(share);

        _viewerLayer.Children.Add(bottom);
        UpdateViewerBars();
    }

    private FrameworkElement PlaceholderMedia(string iconData)
    {
        var fill = new Border { Background = ChatColors.Vertical(Design.C(0xFF1F1245), Design.C(0xFF05060D)) };
        var grid = new Grid();
        grid.Children.Add(fill);
        var icon = Ic(iconData, 120, Design.C(0xD9FFFFFF), 1.4);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.VerticalAlignment = VerticalAlignment.Center;
        icon.IsHitTestVisible = false;
        grid.Children.Add(icon);
        return grid;
    }

    private FrameworkElement ViewerZone(int direction)
    {
        var zone = new Border { Background = Design.Solid(Design.C(0x01000000)) };
        zone.PointerPressed += (_, _) =>
        {
            _viewerPressStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _viewerPaused = true;
        };
        zone.PointerReleased += (_, _) => _viewerPaused = false;
        zone.PointerCanceled += (_, _) => _viewerPaused = false;
        zone.Tapped += (_, e) =>
        {
            e.Handled = true;
            _viewerPaused = false;
            if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _viewerPressStart < 280)
                AdvanceStory(direction);
        };
        return zone;
    }

    private void UpdateViewerLike(string storyId)
    {
        if (_viewerLikeHost == null) return;
        _viewerLikeHost.Children.Clear();
        var liked = _likedStoryIds.Contains(storyId);
        _viewerLikeHost.Children.Add(Ic(liked ? Design.Icons.HeartFill : Design.Icons.Heart, 18, liked ? Design.C(0xFFFF5D8F) : Design.White));
    }

    private void TrySendViewerReply()
    {
        if (_viewerReplyBusy || _viewerSlides.Count == 0) return;
        if (_viewerIndex < 0 || _viewerIndex >= _viewerSlides.Count) return;
        var storyId = _viewerSlides[_viewerIndex].Story.Id;
        var text = _viewerReplyText.Trim();
        if (text.Length == 0) return;
        _viewerReplyBusy = true;
        var box = _viewerReplyBox;
        if (box != null) box.IsEnabled = false;
        SendStoryReplyAsync(storyId, text, box ?? new TextBox(), ok =>
        {
            _viewerReplyBusy = false;
            if (box != null) box.IsEnabled = true;
            if (ok)
            {
                _viewerReplyText = "";
                ShowToast(_t.ReplySent);
                if (_viewerVisible)
                {
                    if (_viewerIndex >= 0 && _viewerIndex < _viewerSlides.Count)
                        UpdateViewerLike(_viewerSlides[_viewerIndex].Story.Id);
                    if (_viewerReplyBox != null) _viewerReplyBox.Text = "";
                }
            }
        });
    }

    private void RefreshViewerLikeOnly()
    {
        if (!_viewerVisible || _viewerSlides.Count == 0) return;
        if (_viewerIndex < 0 || _viewerIndex >= _viewerSlides.Count) return;
        UpdateViewerLike(_viewerSlides[_viewerIndex].Story.Id);
    }

    // ---------- Dialogs ----------

    private void OpenDialog(string kind, ChatFolder? folder, ChatItem? chat)
    {
        _dialogKind = kind;
        _dialogFolder = folder;
        _dialogChat = chat;
        _dialogBusy = false;
        _dialogError = null;
        if (kind == "editFolder" && folder != null)
        {
            _dialogName = folder.Name ?? "";
            _dialogIcon = FolderIconKeys.Contains(folder.Icon ?? "") ? folder.Icon! : "folder";
            _dialogRule = FolderRuleKey(folder);
        }
        else
        {
            _dialogName = "";
            _dialogIcon = "folder";
            _dialogRule = "direct";
        }
        _dialogVisibility = "private";
        BuildDialog();
    }

    private void CloseDialog()
    {
        if (_dialogBusy) return;
        _dialogKind = "";
        _dialogFolder = null;
        _dialogChat = null;
        _dialogError = null;
        _dialogLayer.Visibility = Visibility.Collapsed;
        _dialogLayer.Children.Clear();
    }

    private void BuildDialog()
    {
        _dialogLayer.Children.Clear();
        if (_dialogKind.Length == 0)
        {
            _dialogLayer.Visibility = Visibility.Collapsed;
            return;
        }
        _dialogLayer.Visibility = Visibility.Visible;

        var scrim = new Grid { Background = Design.Solid(Design.C(0x01000000)) };
        OnTap(scrim, CloseDialog, hover: false);
        _dialogLayer.Children.Add(scrim);

        var col = new StackPanel { Orientation = Orientation.Vertical, Spacing = 0 };
        string title;
        string? confirmText = null;
        string? confirmDangerText = null;
        Action? confirmAction = null;

        switch (_dialogKind)
        {
            case "newGroup":
            case "newChannel":
            {
                var isGroup = _dialogKind == "newGroup";
                title = isGroup ? _t.NewGroup : _t.NewChannel;
                col.Children.Add(DialogTitle(title));
                col.Children.Add(DialogFieldGap(14));
                col.Children.Add(DialogField(isGroup ? _t.GroupName : _t.ChannelName, _dialogName, v => _dialogName = v, 60));
                col.Children.Add(DialogFieldGap(12));
                var chips = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                chips.Children.Add(ChoiceChip(_t.PrivateLabel, _dialogVisibility == "private", () =>
                {
                    _dialogVisibility = "private";
                    BuildDialog();
                }));
                chips.Children.Add(ChoiceChip(_t.PublicLabel, _dialogVisibility == "public", () =>
                {
                    _dialogVisibility = "public";
                    BuildDialog();
                }));
                col.Children.Add(chips);
                confirmText = _t.Create;
                confirmAction = () => SaveNewChatAsync(isGroup ? "group" : "channel", _dialogName.Trim(), _dialogVisibility);
                break;
            }
            case "newFolder":
            case "editFolder":
            {
                title = _dialogKind == "newFolder" ? _t.NewFolder : _t.RenameFolder;
                col.Children.Add(DialogTitle(title));
                col.Children.Add(DialogFieldGap(14));
                col.Children.Add(DialogField(_t.FolderName, _dialogName, v => _dialogName = v, 30));
                col.Children.Add(DialogFieldGap(12));
                col.Children.Add(Txt(_t.FolderIcon, 12, "regular", Design.C(0xFFA9A6C4)));
                col.Children.Add(DialogFieldGap(6));
                var iconGrid = new StackPanel { Orientation = Orientation.Vertical, Spacing = 6 };
                foreach (var rowKeys in FolderIconKeys.Chunk(6))
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                    foreach (var key in rowKeys)
                    {
                        var k = key;
                        var selected = _dialogIcon == k;
                        row.Children.Add(IconChoice(FolderIconData(k), selected, () =>
                        {
                            _dialogIcon = k;
                            BuildDialog();
                        }));
                    }
                    iconGrid.Children.Add(row);
                }
                col.Children.Add(iconGrid);
                col.Children.Add(DialogFieldGap(12));
                col.Children.Add(Txt(_t.ShowChats, 12, "regular", Design.C(0xFFA9A6C4)));
                col.Children.Add(DialogFieldGap(6));
                var ruleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                ruleRow.Children.Add(ChoiceChip(_t.RuleDirect, _dialogRule == "direct", () => { _dialogRule = "direct"; BuildDialog(); }));
                ruleRow.Children.Add(ChoiceChip(_t.RuleGroups, _dialogRule == "group", () => { _dialogRule = "group"; BuildDialog(); }));
                ruleRow.Children.Add(ChoiceChip(_t.RuleChannels, _dialogRule == "channel", () => { _dialogRule = "channel"; BuildDialog(); }));
                ruleRow.Children.Add(ChoiceChip(_t.RuleUnread, _dialogRule == "unread", () => { _dialogRule = "unread"; BuildDialog(); }));
                var ruleScroll = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    HorizontalScrollMode = ScrollMode.Auto,
                    VerticalScrollMode = ScrollMode.Disabled,
                    Content = ruleRow,
                };
                col.Children.Add(ruleScroll);
                confirmText = _t.Save;
                var folder = _dialogKind == "editFolder" ? _dialogFolder : null;
                confirmAction = () => SaveFolderAsync(folder, _dialogName.Trim(), _dialogIcon, _dialogRule);
                break;
            }
            case "deleteChat":
            case "leaveChat":
            case "deleteFolder":
            {
                var chat = _dialogChat;
                var folder = _dialogFolder;
                var deleteChat = _dialogKind == "deleteChat";
                var leaveChat = _dialogKind == "leaveChat";
                title = deleteChat ? _t.DeleteChat : leaveChat ? _t.LeaveChat : _t.DeleteFolder;
                var message = deleteChat ? _t.DeleteChatConfirm : leaveChat ? _t.LeaveChatConfirm : _t.DeleteFolderConfirm;
                col.Children.Add(DialogTitle(title));
                col.Children.Add(DialogFieldGap(8));
                col.Children.Add(Txt(message, 13.5, "regular", Design.C(0xFFB3B1D2), wrap: true));
                confirmText = deleteChat || !leaveChat && !deleteChat ? _t.Delete : _t.LeaveChat;
                if (deleteChat)
                    confirmAction = () => { if (chat != null) DeleteChatAsync(chat); };
                else if (leaveChat)
                    confirmAction = () => { if (chat != null) LeaveChatAsync(chat); };
                else
                    confirmAction = () => { if (folder != null) DeleteFolderAsync(folder); };
                confirmDangerText = confirmText;
                break;
            }
            default:
                _dialogKind = "";
                _dialogLayer.Visibility = Visibility.Collapsed;
                return;
        }

        if (_dialogError != null)
        {
            col.Children.Add(DialogFieldGap(8));
            col.Children.Add(Txt(_dialogError, 12, "regular", ChatColors.Danger, wrap: true));
        }
        col.Children.Add(DialogFieldGap(16));

        var buttons = new Grid { ColumnSpacing = 10 };
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var cancel = DialogButton(_t.Cancel, false, false, true, false, CloseDialog);
        Grid.SetColumn(cancel, 0);
        buttons.Children.Add(cancel);
        var primary = DialogButton(confirmText ?? _t.Save, true, confirmDangerText != null, !_dialogBusy && _dialogName.Trim().Length > 0 || confirmDangerText != null, _dialogBusy, () =>
        {
            if (_dialogBusy) return;
            if (confirmAction != null) confirmAction();
        });
        if (_dialogBusy) primary.IsEnabled = false;
        Grid.SetColumn(primary, 1);
        buttons.Children.Add(primary);
        col.Children.Add(buttons);

        var card = GlassCard(24, 18, col, 0.32);
        card.Width = 340;
        card.HorizontalAlignment = HorizontalAlignment.Center;
        card.VerticalAlignment = VerticalAlignment.Center;
        card.RenderTransformOrigin = new Point(0.5, 0.5);
        var tr = new CompositeTransform();
        card.RenderTransform = tr;
        _dialogLayer.Children.Add(card);
        var sb = new Storyboard();
        AddAnim(sb, card, "Opacity", 0, 1, 160);
        AddAnim(sb, tr, "ScaleX", 0.94, 1, 200);
        AddAnim(sb, tr, "ScaleY", 0.94, 1, 200);
        card.Opacity = 0;
        sb.Begin();
    }

    private TextBlock DialogTitle(string text) => Txt(text, 19, "bold", Design.C(0xFFF5F3FF));

    private static Border DialogFieldGap(double height) => new() { Height = height };

    private FrameworkElement DialogField(string placeholder, string value, Action<string> onChange, int maxLength)
    {
        var host = new Grid();
        var ph = new TextBlock
        {
            Text = placeholder,
            Foreground = Design.Solid(Design.C(0xFF8E90B2)),
            FontSize = 14,
            FontFamily = Design.Font(_lang, "regular"),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
            Visibility = value.Length == 0 ? Visibility.Visible : Visibility.Collapsed,
        };
        host.Children.Add(ph);
        var box = new TextBox
        {
            Text = value,
            FontSize = 14,
            FontFamily = Design.Font(_lang, "regular"),
            MaxLength = maxLength,
            VerticalAlignment = VerticalAlignment.Center,
        };
        StyleFlatBox(box);
        host.Children.Add(box);
        box.TextChanged += (_, _) =>
        {
            var text = box.Text ?? "";
            onChange(text);
            ph.Visibility = text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        };
        return new Border
        {
            Height = 48,
            CornerRadius = new CornerRadius(14),
            Background = Design.Solid(Design.C(0xCC161331)),
            BorderBrush = Design.Solid(Design.C(0xFF35315E)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 0, 14, 0),
            Child = host,
        };
    }

    private FrameworkElement ChoiceChip(string label, bool selected, Action onClick)
    {
        var chip = new Border
        {
            CornerRadius = new CornerRadius(999),
            Background = selected
                ? ChatColors.Linear(Design.C(0xFF934BFF), Design.C(0xFF5B45FF))
                : (Brush)Design.Solid(Design.C(0xCC14192E)),
            BorderBrush = Design.Solid(selected ? Design.C(0x8CA474FF) : Design.C(0x615E5E94)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 8, 14, 8),
            Child = Txt(label, 12.5, "medium", selected ? Design.White : Design.C(0xFFDCDAF0)),
        };
        OnTap(chip, onClick);
        return chip;
    }

    private FrameworkElement IconChoice(string iconData, bool selected, Action onClick)
    {
        var tile = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(12),
            Background = selected
                ? ChatColors.Linear(Design.C(0xFF934BFF), Design.C(0xFF5B45FF))
                : (Brush)Design.Solid(Design.C(0xCC14192E)),
            BorderBrush = Design.Solid(selected ? Design.C(0x8CA474FF) : Design.C(0x3D5E5E94)),
            BorderThickness = new Thickness(1),
            Child = Ic(iconData, 18, selected ? Design.White : Design.C(0xFFDCDAF0)),
        };
        OnTap(tile, onClick);
        return tile;
    }

    private Button DialogButton(string text, bool primary, bool danger, bool enabled, bool busy, Action onClick)
    {
        Brush background;
        if (danger) background = ChatColors.Linear(Design.C(0xFFFF5D7A), Design.C(0xFFD63F7A));
        else if (primary) background = ChatColors.Linear(Design.C(0xFF8B5CF6), Design.C(0xFF3B82F6));
        else background = Design.Solid(Design.C(0xCC161331));

        var button = new Button
        {
            Height = 48,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(16),
            Background = background,
            BorderBrush = Design.Solid(primary || danger ? Design.C(0x26FFFFFF) : Design.C(0xFF35315E)),
            BorderThickness = new Thickness(1),
            IsEnabled = enabled && !busy,
            Content = new TextBlock
            {
                Text = text,
                Foreground = Design.Solid(enabled ? Design.White : Design.C(0x80FFFFFF)),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Design.Font(_lang, "semibold"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        button.Click += (_, _) => onClick();
        return button;
    }
}
