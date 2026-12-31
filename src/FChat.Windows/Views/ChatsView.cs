using FChat.Windows.Controls;
using FChat.Windows.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI;

namespace FChat.Windows.Views;

/// <summary>Chats page. Same data and actions as the Android app, laid out for desktop windows.</summary>
public enum ConnectionState { Offline, Updating, Connected }

public sealed partial class ChatsView : UserControl
{
    private const double TabletBreakpoint = 760;
    private const double DesktopBreakpoint = 1160;
    private const double DesignWidth = 390;
    private const long StoryDurationMs = 4500;

    private readonly Api _api;
    private readonly AppStore _store;
    private readonly Action _onSignOut;
    private readonly Action _onAddAccount;
    private readonly Action<string> _onSwitchAccount;

    private string _token = "";
    private string _lang = "en";
    private bool _dark = true;
    private string? _displayName;
    private string? _email;
    private ChatLoc _t = ChatLoc.For("en");

    private bool _started;
    private bool _compact = true;
    private bool _desktop;
    private double _scale = 1.0;
    private double _viewportW = 1120;
    private double _viewportH = 820;

    private List<ChatItem> _chats = new();
    private List<ChatStory> _stories = new();
    private List<ChatFolder> _folders = new();
    private ApiUser? _me;
    private bool _loading = true;
    private string? _error;
    private string? _activeFolderId;
    private bool _archivedOnly;
    private string _query = "";
    private bool _searching;
    private bool _accountMenuOpen;
    private bool _moreMenuOpen;
    private bool _notifOpen;
    private bool _viewerVisible;
    private bool _sheetOpen;
    private StoryGroup? _viewerGroup;
    private ChatItem? _sheetChat;
    private ChatFolder? _sheetFolder;
    private ChatItem? _selectedChat;
    private readonly HashSet<string> _likedStoryIds = new();

    private DispatcherQueueTimer? _pollTimer;
    private DispatcherQueueTimer? _toastTimer;
    private DispatcherQueueTimer? _blinkTimer;
    private RealtimeClient? _realtime;
    private ConnectionState _connState = ConnectionState.Offline;
    private Icon? _brandLogoIcon;
    private TextBlock? _brandStatusText;
    private bool _blinkOn;

    // Dialog state.
    private string _dialogKind = "";
    private ChatFolder? _dialogFolder;
    private ChatItem? _dialogChat;
    private bool _dialogBusy;
    private string? _dialogError;

    // Story viewer state.
    private DispatcherQueueTimer? _storyTimer;
    private List<ViewerSlide> _viewerSlides = new();
    private int _viewerIndex;
    private long _viewerElapsed;
    private bool _viewerPaused;
    private long _viewerPressStart;
    private readonly List<Border> _viewerBarFills = new();

    // Design canvas parts.
    private readonly Grid _root = new();
    private readonly Grid _backdrop = new();
    private readonly Canvas _layoutHost = new();
    private readonly Border _leftFrame = new();
    private readonly Viewbox _leftView = new() { Stretch = Stretch.Fill };
    private readonly Grid _canvas = new();
    private readonly Viewbox _rightView = new() { Stretch = Stretch.Fill, Visibility = Visibility.Collapsed };
    private readonly Grid _rightCanvas = new();
    private readonly Canvas _blobCanvas = new() { IsHitTestVisible = false };
    private readonly Grid _main = new();
    private readonly Grid _topBarHost = new();
    private readonly ScrollViewer _storyScroll = new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        HorizontalScrollMode = ScrollMode.Auto,
        VerticalScrollMode = ScrollMode.Disabled,
        Height = 82,
    };
    private readonly StackPanel _storyStack = new() { Orientation = Orientation.Horizontal };
    private readonly ScrollViewer _filterScroll = new()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        HorizontalScrollMode = ScrollMode.Auto,
        VerticalScrollMode = ScrollMode.Disabled,
        Height = 31,
    };
    private readonly StackPanel _filterStack = new() { Orientation = Orientation.Horizontal, Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid _listHost = new();
    private readonly ScrollViewer _listScroll = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
    };
    private readonly StackPanel _chatStack = new() { Spacing = 8, Margin = new Thickness(12, 2, 12, 10) };
    private readonly Grid _navHost = new();
    private Border? _navBadge;
    private TextBlock? _navBadgeText;

    private readonly Grid _menuLayer = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _sheetLayer = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _toastHost = new() { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(24, 0, 24, 104) };
    private readonly Grid _notifLayer = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _viewerLayer = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _dialogLayer = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _convLayer = new() { Visibility = Visibility.Collapsed };
    private readonly Grid _detailHost = new();

    public ChatsView(Api api, AppStore store, Action onSignOut, Action onAddAccount, Action<string> onSwitchAccount)
    {
        _api = api;
        _store = store;
        _onSignOut = onSignOut;
        _onAddAccount = onAddAccount;
        _onSwitchAccount = onSwitchAccount;
        IsTabStop = false;
        Content = _root;

        BuildRoot();
        SizeChanged += (_, e) => Relayout(e.NewSize.Width, e.NewSize.Height);
        Loaded += (_, _) =>
        {
            if (ActualWidth > 0 && ActualHeight > 0) Relayout(ActualWidth, ActualHeight);
        };
    }

    public void SetSession(string token, string lang, bool dark, string? displayName, string? email)
    {
        var languageChanged = _lang != lang;
        _lang = lang;
        _dark = dark;
        _displayName = displayName;
        _email = email;
        _t = ChatLoc.For(lang);

        if (string.IsNullOrEmpty(token))
        {
            StopSession();
            _token = "";
            return;
        }
        if (_token == token && _started)
        {
            if (languageChanged)
            {
                if (_convRoot != null)
                {
                    BuildConversationShell();
                    RenderConversationAll();
                    PlaceConversation();
                }
                RenderTopBar();
                RenderStories();
                RenderFilters();
                RenderChats();
                RenderNav();
                UpdateDetail();
            }
            return;
        }

        StopSession();
        _token = token;
        _started = true;
        _loading = true;
        _error = null;
        _chats = new();
        _stories = new();
        _folders = new();
        _me = null;
        _activeFolderId = null;
        _archivedOnly = false;
        _query = "";
        _searching = false;
        _selectedChat = null;
        _convChatId = "";
        _convRoot = null;
        _convMessages = new();
        _convPinned = new();
        _convTyping.Clear();
        _convLayer.Children.Clear();
        _convLayer.Visibility = Visibility.Collapsed;
        _accountMenuOpen = false;
        _moreMenuOpen = false;
        _notifOpen = false;
        _viewerVisible = false;
        _sheetOpen = false;

        StartSession();
        RenderAll();
    }

    private void StartSession()
    {
        _ = LoadDataAsync(true);
        StartConversationTimers();

        var pollTick = 0;
        _pollTimer = DispatcherQueue.CreateTimer();
        _pollTimer.Interval = TimeSpan.FromSeconds(5);
        _pollTimer.IsRepeating = true;
        _pollTimer.Tick += async (_, _) =>
        {
            if (!_started) return;
            pollTick++;
            if (_connState == ConnectionState.Offline || pollTick % 5 == 0)
            {
                pollTick = 0;
                await LoadDataAsync(false);
            }
        };
        _pollTimer.Start();

        _blinkTimer = DispatcherQueue.CreateTimer();
        _blinkTimer.Interval = TimeSpan.FromMilliseconds(520);
        _blinkTimer.IsRepeating = true;
        _blinkTimer.Tick += (_, _) =>
        {
            _blinkOn = !_blinkOn;
            if (_connState == ConnectionState.Updating) ApplyBrandStatus();
        };
        _blinkTimer.Start();

        _realtime?.Close();
        _realtime = new RealtimeClient(_token, raw =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!_started) return;
                HandleRealtimeEvent(raw);
                if (!raw.Contains("\"typing\"")) _ = LoadDataAsync(false);
            });
        });
        _realtime.Connect();
    }

    public void StopSession()
    {
        _started = false;
        _pollTimer?.Stop();
        _pollTimer = null;
        _blinkTimer?.Stop();
        _blinkTimer = null;
        _brandLogoIcon = null;
        _brandStatusText = null;
        _blinkOn = false;
        _realtime?.Close();
        _realtime = null;
        StopStoryTimer();
        StopConversationTimers();
        _convRoot = null;
        _convChatId = "";
        _convLayer.Children.Clear();
        _convLayer.Visibility = Visibility.Collapsed;
        _detailHost.Children.Clear();
    }

    // ---------- Data ----------

    private string ErrText(ApiException ex)
    {
        if (ex.Code == "network") return _t.NetworkError;
        return string.IsNullOrWhiteSpace(ex.ServerMessage) ? _t.GenericError : ex.ServerMessage;
    }

    private void HandleError(ApiException ex)
    {
        if (ex.Status == 401)
        {
            ShowToast(_t.SessionExpired);
            _onSignOut();
        }
        else
        {
            ShowToast(ErrText(ex));
        }
    }

    private async Task LoadDataAsync(bool showSpinner)
    {
        var online = ApiCache.IsOnline();
        ApiCache.BeginFetch();
        _connState = online ? ConnectionState.Updating : ConnectionState.Offline;
        if (showSpinner)
        {
            _loading = true;
            _error = null;
            RenderChats();
        }
        RenderTopBar();
        try
        {
            var user = await _api.MeAsync(_token);
            if (!_started) return;
            _me = user;

            var freshChats = await _api.FetchChatsAsync(_token);
            if (!_started) return;
            _chats = freshChats;
            if (_selectedChat != null)
            {
                var refreshed = freshChats.FirstOrDefault(c => c.Id == _selectedChat.Id);
                if (refreshed == null)
                {
                    _selectedChat = null;
                    _convRoot = null;
                    _convChatId = "";
                    _convLayer.Children.Clear();
                    _convLayer.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _selectedChat = refreshed;
                    if (_convChatId == refreshed.Id) RenderConversationHeader();
                }
            }

            List<ChatFolder> freshFolders;
            try
            {
                freshFolders = await _api.FetchFoldersAsync(_token);
            }
            catch
            {
                freshFolders = new();
            }
            if (!_started) return;

            if (freshFolders.Count == 0 && !_store.FoldersSeeded)
            {
                freshFolders = await SeedFoldersAsync();
                if (freshFolders.Count == 0)
                {
                    try
                    {
                        freshFolders = await _api.FetchFoldersAsync(_token);
                    }
                    catch
                    {
                        freshFolders = new();
                    }
                }
                _store.FoldersSeeded = true;
            }
            _folders = freshFolders;
            if (_activeFolderId != null && _folders.All(f => f.Id != _activeFolderId)) _activeFolderId = null;

            try
            {
                _stories = await _api.FetchStoriesAsync(_token);
            }
            catch
            {
                _stories = new();
            }
            if (!_started) return;
            _error = null;
        }
        catch (ApiException ex)
        {
            if (!_started) return;
            _connState = ConnectionState.Offline;
            if (ex.Status == 401)
            {
                ShowToast(_t.SessionExpired);
                _onSignOut();
                return;
            }
            if (_chats.Count == 0) _error = ErrText(ex);
        }
        catch
        {
            _connState = ConnectionState.Offline;
            if (_chats.Count == 0) _error = _t.LoadFailed;
        }
        finally
        {
            _loading = false;
            _connState = ApiCache.IsOnline() && !ApiCache.UsedCache
                ? ConnectionState.Connected
                : ConnectionState.Offline;
        }
        if (!_started) return;
        RenderAll();
    }

    private async Task<List<ChatFolder>> SeedFoldersAsync()
    {
        var defaults = new[]
        {
            new[] { "Personal", "user", "direct" },
            new[] { "Groups", "group", "group" },
            new[] { "Channels", "channel", "channel" },
            new[] { "Unread", "unread", "unread" },
        };
        var created = new List<ChatFolder>();
        foreach (var item in defaults)
        {
            try
            {
                var folder = await _api.CreateFolderAsync(_token, item[0], item[1], item[2]);
                if (!string.IsNullOrEmpty(folder.Id)) created.Add(folder);
            }
            catch
            {
                // Skip a folder that the server does not accept.
            }
        }
        return created;
    }

    // ---------- Actions ----------

    private void ReplaceChat(ChatItem updated)
    {
        if (string.IsNullOrEmpty(updated.Id)) return;
        _chats = _chats.Select(c => c.Id == updated.Id ? updated : c).ToList();
        if (_selectedChat != null && _selectedChat.Id == updated.Id) _selectedChat = updated;
    }

    private async void TogglePinAsync(ChatItem chat)
    {
        try
        {
            var updated = await _api.SetChatPinnedAsync(_token, chat.Id, !chat.Pinned);
            ReplaceChat(updated);
            ShowToast(_t.ChatUpdated);
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
        RenderAll();
    }

    private async void ToggleMuteAsync(ChatItem chat)
    {
        try
        {
            var updated = await _api.SetChatMutedAsync(_token, chat.Id, !chat.Muted);
            ReplaceChat(updated);
            ShowToast(_t.ChatUpdated);
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
        RenderAll();
    }

    private async void ToggleReadAsync(ChatItem chat)
    {
        try
        {
            if (chat.UnreadCount > 0)
            {
                await _api.MarkChatReadAsync(_token, chat.Id);
                chat.UnreadCount = 0;
                ShowToast(_t.MarkedRead);
            }
            else
            {
                var updated = await _api.MarkChatUnreadAsync(_token, chat.Id);
                ReplaceChat(updated);
                ShowToast(_t.ChatUpdated);
            }
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
        RenderAll();
    }

    private async void ToggleArchiveAsync(ChatItem chat)
    {
        try
        {
            var updated = await _api.SetChatArchivedAsync(_token, chat.Id, !chat.Archived);
            ReplaceChat(updated);
            ShowToast(_t.ChatUpdated);
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
        RenderAll();
    }

    private void MarkStoryViewed(string storyId)
    {
        var story = _stories.FirstOrDefault(s => s.Id == storyId);
        if (story == null || story.Viewed) return;
        story.Viewed = true;
        _ = Task.Run(async () =>
        {
            try
            {
                await _api.ViewStoryAsync(_token, storyId);
            }
            catch
            {
                // A failed view count must not break the viewer.
            }
        });
        RenderStories();
        if (_notifOpen) BuildNotificationsPanel();
    }

    private async void LikeStoryAsync(string storyId)
    {
        try
        {
            await _api.ReactStoryAsync(_token, storyId, "\u2764\uFE0F");
            if (_likedStoryIds.Contains(storyId)) _likedStoryIds.Remove(storyId);
            else _likedStoryIds.Add(storyId);
            RefreshViewerLikeOnly();
        }
        catch (ApiException ex)
        {
            HandleError(ex);
        }
    }

    private async void ClearAllNotificationsAsync()
    {
        var unreadChats = _chats.Where(c => c.UnreadCount > 0).ToList();
        var unviewedStories = _stories.Where(s => !s.Mine && !s.Viewed).ToList();
        foreach (var chat in unreadChats)
        {
            chat.UnreadCount = 0;
            try
            {
                await _api.MarkChatReadAsync(_token, chat.Id);
            }
            catch
            {
                // Continue with the other items.
            }
        }
        foreach (var story in unviewedStories)
        {
            story.Viewed = true;
            try
            {
                await _api.ViewStoryAsync(_token, story.Id);
            }
            catch
            {
                // Continue with the other items.
            }
        }
        ShowToast(_t.NotificationsCleared);
        RenderAll();
    }

    private async void SaveNewChatAsync(string kind, string name, string visibility)
    {
        if (_dialogBusy) return;
        _dialogBusy = true;
        _dialogError = null;
        BuildDialog();
        try
        {
            var created = await _api.CreateChatAsync(_token, kind, name, visibility);
            if (!string.IsNullOrEmpty(created.Id)) _chats.Add(created);
            _activeFolderId = null;
            _archivedOnly = false;
            _query = "";
            _dialogKind = "";
            ShowToast(kind == "group" ? _t.GroupCreated : _t.ChannelCreated);
        }
        catch (ApiException ex)
        {
            if (ex.Status == 401)
            {
                _dialogKind = "";
                _dialogLayer.Visibility = Visibility.Collapsed;
                HandleError(ex);
            }
            else
            {
                _dialogError = ErrText(ex);
            }
        }
        finally
        {
            _dialogBusy = false;
        }
        BuildDialog();
        RenderAll();
    }

    private async void SaveFolderAsync(ChatFolder? folder, string name, string icon, string rule)
    {
        if (_dialogBusy) return;
        _dialogBusy = true;
        _dialogError = null;
        BuildDialog();
        try
        {
            if (folder == null)
            {
                var created = await _api.CreateFolderAsync(_token, name, icon, rule);
                _folders.Add(created);
                _activeFolderId = created.Id;
                ShowToast(_t.FolderCreated);
            }
            else
            {
                var updated = await _api.UpdateFolderAsync(_token, folder.Id, name, icon, rule);
                _folders = _folders.Select(f => f.Id == updated.Id ? updated : f).ToList();
                ShowToast(_t.FolderUpdated);
            }
            _dialogKind = "";
        }
        catch (ApiException ex)
        {
            if (ex.Status == 401)
            {
                _dialogKind = "";
                _dialogLayer.Visibility = Visibility.Collapsed;
                HandleError(ex);
                _dialogBusy = false;
                RenderAll();
                return;
            }
            _dialogError = ErrText(ex);
        }
        finally
        {
            _dialogBusy = false;
        }
        BuildDialog();
        RenderAll();
    }

    private async void DeleteChatAsync(ChatItem chat)
    {
        if (_dialogBusy) return;
        _dialogBusy = true;
        _dialogError = null;
        BuildDialog();
        try
        {
            await _api.DeleteChatAsync(_token, chat.Id);
            _chats.RemoveAll(c => c.Id == chat.Id);
            if (_selectedChat?.Id == chat.Id) _selectedChat = null;
            _dialogKind = "";
            ShowToast(_t.ChatDeleted);
        }
        catch (ApiException ex)
        {
            if (ex.Status == 401)
            {
                _dialogKind = "";
                _dialogLayer.Visibility = Visibility.Collapsed;
                HandleError(ex);
                _dialogBusy = false;
                RenderAll();
                return;
            }
            _dialogError = ErrText(ex);
        }
        finally
        {
            _dialogBusy = false;
        }
        BuildDialog();
        RenderAll();
    }

    private async void LeaveChatAsync(ChatItem chat)
    {
        if (_dialogBusy) return;
        _dialogBusy = true;
        _dialogError = null;
        BuildDialog();
        try
        {
            await _api.LeaveChatAsync(_token, chat.Id);
            _chats.RemoveAll(c => c.Id == chat.Id);
            if (_selectedChat?.Id == chat.Id) _selectedChat = null;
            _dialogKind = "";
            ShowToast(_t.LeftChat);
        }
        catch (ApiException ex)
        {
            if (ex.Status == 401)
            {
                _dialogKind = "";
                _dialogLayer.Visibility = Visibility.Collapsed;
                HandleError(ex);
                _dialogBusy = false;
                RenderAll();
                return;
            }
            _dialogError = ErrText(ex);
        }
        finally
        {
            _dialogBusy = false;
        }
        BuildDialog();
        RenderAll();
    }

    private async void DeleteFolderAsync(ChatFolder folder)
    {
        if (_dialogBusy) return;
        _dialogBusy = true;
        _dialogError = null;
        BuildDialog();
        try
        {
            await _api.DeleteFolderAsync(_token, folder.Id);
            _folders.RemoveAll(f => f.Id == folder.Id);
            if (_activeFolderId == folder.Id) _activeFolderId = null;
            _dialogKind = "";
            ShowToast(_t.FolderDeleted);
        }
        catch (ApiException ex)
        {
            if (ex.Status == 401)
            {
                _dialogKind = "";
                _dialogLayer.Visibility = Visibility.Collapsed;
                HandleError(ex);
                _dialogBusy = false;
                RenderAll();
                return;
            }
            _dialogError = ErrText(ex);
        }
        finally
        {
            _dialogBusy = false;
        }
        BuildDialog();
        RenderAll();
    }

    private async void SendStoryReplyAsync(string storyId, string text, TextBox input, Action<bool> done)
    {
        try
        {
            await _api.ReplyStoryAsync(_token, storyId, text);
            done(true);
        }
        catch (ApiException ex)
        {
            if (ex.Status == 401)
            {
                ShowToast(_t.SessionExpired);
                _onSignOut();
            }
            else
            {
                ShowToast(ErrText(ex));
            }
            done(false);
        }
    }

    // ---------- Toast ----------

    private void ShowToast(string message)
    {
        _toastHost.Children.Clear();
        var border = new Border
        {
            Background = Design.Solid(Design.C(0xF511142A)),
            BorderBrush = Design.Solid(Design.C(0x479280E6)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(14, 9, 14, 9),
            Opacity = 0,
            Child = new TextBlock
            {
                Text = message,
                Foreground = Design.Solid(Design.C(0xFFECEBFF)),
                FontSize = 12,
                FontWeight = Microsoft.UI.Text.FontWeights.Medium,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = Design.Font(_lang, "medium"),
            },
        };
        _toastHost.Children.Add(border);
        _toastHost.Visibility = Visibility.Visible;
        AnimateOpacity(border, 0, 1, 160);

        _toastTimer?.Stop();
        _toastTimer = DispatcherQueue.CreateTimer();
        _toastTimer.Interval = TimeSpan.FromMilliseconds(2400);
        _toastTimer.IsRepeating = false;
        _toastTimer.Tick += (_, _) =>
        {
            if (_toastHost.Children.Count > 0 && _toastHost.Children[0] is FrameworkElement current)
            {
                var sb = new Storyboard();
                var anim = new DoubleAnimation { From = 1, To = 0, Duration = new Duration(TimeSpan.FromMilliseconds(150)) };
                Storyboard.SetTarget(anim, current);
                Storyboard.SetTargetProperty(anim, "Opacity");
                sb.Children.Add(anim);
                var host = _toastHost;
                sb.Completed += (_, _) =>
                {
                    host.Visibility = Visibility.Collapsed;
                    host.Children.Clear();
                };
                sb.Begin();
            }
        };
        _toastTimer.Start();
    }

    // ---------- Small animation helpers ----------

    private static CubicEase EaseOut() => new() { EasingMode = EasingMode.EaseOut };

    private void AnimateOpacity(FrameworkElement el, double from, double to, int ms)
    {
        var sb = new Storyboard();
        var anim = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(ms)),
            EasingFunction = EaseOut(),
        };
        Storyboard.SetTarget(anim, el);
        Storyboard.SetTargetProperty(anim, "Opacity");
        sb.Children.Add(anim);
        sb.Begin();
    }

    private void AnimateIn(FrameworkElement host, CompositeTransform t, double fromScale, double fromY, int ms = 240)
    {
        host.Visibility = Visibility.Visible;
        host.Opacity = 0;
        t.ScaleX = fromScale;
        t.ScaleY = fromScale;
        t.TranslateY = fromY;
        var sb = new Storyboard();
        AddAnim(sb, host, "Opacity", 0, 1, 180);
        AddAnim(sb, t, "ScaleX", fromScale, 1, ms);
        AddAnim(sb, t, "ScaleY", fromScale, 1, ms);
        AddAnim(sb, t, "TranslateY", fromY, 0, 220);
        sb.Begin();
    }

    private void AnimateOut(FrameworkElement host, CompositeTransform t, double toScale, double toY, int ms = 180)
    {
        var sb = new Storyboard();
        AddAnim(sb, host, "Opacity", host.Opacity, 0, ms);
        AddAnim(sb, t, "ScaleX", t.ScaleX, toScale, ms);
        AddAnim(sb, t, "ScaleY", t.ScaleY, toScale, ms);
        AddAnim(sb, t, "TranslateY", t.TranslateY, toY, ms);
        sb.Completed += (_, _) =>
        {
            host.Visibility = Visibility.Collapsed;
        };
        sb.Begin();
    }

    private void AddAnim(Storyboard sb, DependencyObject target, string property, double from, double to, int ms)
    {
        var anim = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(ms)),
            EasingFunction = EaseOut(),
        };
        Storyboard.SetTarget(anim, target);
        Storyboard.SetTargetProperty(anim, property);
        sb.Children.Add(anim);
    }
}
