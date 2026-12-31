using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using FChat.Windows.Controls;
using FChat.Windows.Services;
using FChat.Windows.Views;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics;
using Windows.UI;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using FontWeight = Windows.UI.Text.FontWeight;

namespace FChat.Windows;

public sealed partial class MainWindow : Window
{
    private enum Step { Loading, Email, Code, Name, Done }

    private static readonly Regex EmailPattern = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$");

    // Same breakpoints and scale rule as the Android app.
    private const double WideBreakpoint = 760;
    private const double BaseFormWidth = 420;

    private readonly Api _api = new();
    private readonly AppStore _store = new();
    private Grid? _chatsHost;
    private ChatsView? _chats;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    private Step _step = Step.Email;
    private bool _dark = true;
    private string _lang = "en";
    private bool _rtl;
    private bool _busy;
    private bool _passwordNeeded;
    private string _delivery = "email";
    private string _email = "";
    private string _token = "";
    private string? _userEmail;
    private string? _userName;
    private string? _error;
    private int _cooldown;

    private double _s = 1.0;
    private double _heroScale = 1.0;
    private bool _wide;
    private double _viewportW = 1120;
    private double _viewportH = 840;

    // Background and page.
    private readonly LinearGradientBrush _bgBrush = new()
    {
        StartPoint = new global::Windows.Foundation.Point(0, 0),
        EndPoint = new global::Windows.Foundation.Point(0, 1),
    };
    private readonly GradientStop _bgStop1 = new();
    private readonly GradientStop _bgStop2 = new();
    private readonly Canvas _blobLayer = new() { IsHitTestVisible = false };
    private readonly Ellipse _blobA = new();
    private readonly Ellipse _blobB = new();
    private readonly ScrollViewer _scroll = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };
    private readonly Grid _page = new();
    private readonly StackPanel _pageStack = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Grid _toggleHost = new();
    private readonly Grid _body = new();

    // Header / hero / footer.
    private readonly StackPanel _toggles = new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Border _langBox = new() { BorderThickness = new Thickness(1) };
    private readonly Border _enChip = new();
    private readonly Border _faChip = new();
    private readonly TextBlock _enLabel = new() { Text = "EN", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
    private readonly TextBlock _faLabel = new() { Text = "فا", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
    private readonly Border _themeButton = new() { BorderThickness = new Thickness(1) };
    private readonly Icon _sunIcon = new(Design.Icons.Sun);
    private readonly Icon _moonIcon = new(Design.Icons.Moon);
    private readonly StackPanel _hero = new() { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Icon _logo = new(Design.Icons.Logo, 13, 86, 64);
    private readonly TextBlock _titleText = new()
    {
        Text = "FChat",
        FontWeight = Microsoft.UI.Text.FontWeights.ExtraBold,
        HorizontalAlignment = HorizontalAlignment.Center,
    };
    private readonly TextBlock _taglineText = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly StackPanel _footer = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Icon _footerLock = new(Design.Icons.Lock);
    private readonly TextBlock _footerText = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Icon _footerHeart = new(Design.Icons.Heart);

    // Step host and panels.
    private readonly StackPanel _stepHost = new() { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel _compactStack = new() { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Grid _wideGrid = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel _wideRight = new() { Orientation = Orientation.Vertical };

    private readonly StackPanel _loadingPanel = new();
    private readonly BusySpinner _loadingSpinner = new();
    private readonly TextBlock _loadingText = new() { HorizontalAlignment = HorizontalAlignment.Center };

    private readonly StackPanel _emailPanel = new();
    private readonly TextBlock _emailHeading = CenterText(Microsoft.UI.Text.FontWeights.Bold);
    private readonly TextBlock _emailSub = CenterWrap();
    private readonly ThemedField _emailField = new(Design.Icons.Mail);
    private readonly StackPanel _emailPwdGroup = new();
    private readonly ThemedField _emailPasswordField = new(Design.Icons.Lock);
    private readonly TextBlock _emailPasswordHint = new() { TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel _emailErrorGroup = new();
    private readonly TextBlock _emailError = CenterWrap();
    private readonly GradientButton _emailPrimary = new() { ShowArrow = true };

    private readonly StackPanel _codePanel = new();
    private readonly TextBlock _codeHeading = CenterText(Microsoft.UI.Text.FontWeights.Bold);
    private readonly TextBlock _codeSub = CenterWrap();
    private readonly ThemedField _codeField = new(Design.Icons.Lock, center: true);
    private readonly StackPanel _codePwdGroup = new();
    private readonly ThemedField _codePasswordField = new(Design.Icons.Lock);
    private readonly TextBlock _codePasswordHint = new() { TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly StackPanel _codeErrorGroup = new();
    private readonly TextBlock _codeError = CenterWrap();
    private readonly GradientButton _codePrimary = new();
    private readonly LinkButton _codeEmailButton = new();
    private readonly LinkButton _codeResendButton = new();
    private readonly LinkButton _codeBackButton = new();

    private readonly StackPanel _namePanel = new();
    private readonly TextBlock _nameHeading = CenterText(Microsoft.UI.Text.FontWeights.Bold);
    private readonly TextBlock _nameSub = CenterWrap();
    private readonly ThemedField _nameField = new(Design.Icons.User);
    private readonly StackPanel _nameErrorGroup = new();
    private readonly TextBlock _nameError = CenterWrap();
    private readonly GradientButton _namePrimary = new();

    private readonly StackPanel _donePanel = new();
    private readonly Border _doneBadge = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Icon _doneBadgeIcon = new(Design.Icons.Check);
    private readonly TextBlock _doneHeading = CenterText(Microsoft.UI.Text.FontWeights.Bold);
    private readonly TextBlock _doneSub = CenterWrap();
    private readonly TextBlock _doneNote = CenterWrap();
    private readonly OutlineButton _signOutButton = new(Design.Icons.User);
    private readonly Border _addBackButton = new();
    private readonly StackPanel _addBackRow = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly Icon _addBackIcon = new(Design.Icons.ChevronLeft);
    private readonly TextBlock _addBackLabel = new() { VerticalAlignment = VerticalAlignment.Center };

    private bool _addingAccount;
    private string? _pendingToken;
    private string? _pendingEmail;
    private string? _pendingName;

    public MainWindow()
    {
        InitializeComponent();
        Title = "FChat";

        _lang = _store.Lang;
        _dark = _store.Dark;
        _email = _store.Email ?? "";
        _token = _store.Token ?? "";
        _userEmail = _store.Email;
        _userName = _store.DisplayName;

        BuildUi();
        SizeAndCenterWindow();

        Root.SizeChanged += (_, args) =>
        {
            _viewportW = args.NewSize.Width;
            _viewportH = args.NewSize.Height;
            LayoutBlobs(args.NewSize.Width, args.NewSize.Height);
            Relayout();
        };
        Root.Loaded += async (_, _) =>
        {
            ApplyFontsTree();
            LayoutBlobs(Root.ActualWidth, Root.ActualHeight);
            Relayout();
            await RestoreSessionAsync();
        };
        _timer.Tick += (_, _) =>
        {
            if (_cooldown > 0) _cooldown--;
            if (_cooldown <= 0) _timer.Stop();
            RefreshUi();
        };

        Relayout();
    }

    private Palette P => _dark ? Design.Dark : Design.Light;

    private static TextBlock CenterText(FontWeight weight) => new()
    {
        FontWeight = weight,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
    };

    private static TextBlock CenterWrap() => new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
    };

    private static FrameworkElement Gap(double height) => new Border { Height = height };

    private void BuildUi()
    {
        _bgStop1.Color = P.BgTop;
        _bgStop2.Color = P.BgBottom;
        _bgBrush.GradientStops.Add(_bgStop1);
        _bgBrush.GradientStops.Add(_bgStop2);
        Root.Background = _bgBrush;

        _blobLayer.Children.Add(_blobA);
        _blobLayer.Children.Add(_blobB);

        // Language and theme switches.
        _enChip.Child = _enLabel;
        _faChip.Child = _faLabel;
        _enChip.Tapped += (_, _) =>
        {
            if (_lang == "en") return;
            _lang = "en";
            _store.Lang = "en";
            RefreshUi();
        };
        _faChip.Tapped += (_, _) =>
        {
            if (_lang == "fa") return;
            _lang = "fa";
            _store.Lang = "fa";
            RefreshUi();
        };
        var langRow = new StackPanel { Orientation = Orientation.Horizontal };
        langRow.Children.Add(_enChip);
        langRow.Children.Add(_faChip);
        _langBox.Child = langRow;

        _themeButton.Tapped += (_, _) =>
        {
            _dark = !_dark;
            _store.Dark = _dark;
            RefreshUi();
        };
        var themeIconHost = new Grid();
        themeIconHost.Children.Add(_sunIcon);
        themeIconHost.Children.Add(_moonIcon);
        _themeButton.Child = themeIconHost;

        _toggles.Children.Add(_langBox);
        _toggles.Children.Add(_themeButton);
        _toggleHost.Children.Add(_toggles);

        // Hero.
        _logo.Shape.Stroke = Design.DiagonalGradient(Design.Accent1, Design.Accent2);
        _hero.Children.Add(_logo);
        _hero.Children.Add(_titleText);
        _hero.Children.Add(_taglineText);

        // Footer.
        _footer.Children.Add(_footerLock);
        _footer.Children.Add(_footerText);
        _footer.Children.Add(_footerHeart);

        // Email field visuals.
        _emailPasswordField.SetPasswordMode(true);
        _codePasswordField.SetPasswordMode(true);

        // Enter and edit handlers.
        _emailField.Submitted += async (_, _) => await StartAsync();
        _emailPasswordField.Submitted += async (_, _) => await StartAsync();
        _codeField.Submitted += async (_, _) => await VerifyAsync();
        _codePasswordField.Submitted += async (_, _) => await SendToEmailAsync();
        _nameField.Submitted += async (_, _) => await SaveNameAsync();

        _emailField.ValueChanged += (_, _) => ClearErrorOnEdit();
        _emailPasswordField.ValueChanged += (_, _) => ClearErrorOnEdit();
        _codePasswordField.ValueChanged += (_, _) => ClearErrorOnEdit();
        _nameField.ValueChanged += (_, _) => ClearErrorOnEdit();
        _codeField.ValueChanged += (_, _) => OnCodeChanged();

        _emailPrimary.Click += async (_, _) => await StartAsync();
        _codePrimary.Click += async (_, _) => await VerifyAsync();
        _namePrimary.Click += async (_, _) => await SaveNameAsync();
        _codeEmailButton.Click += async (_, _) => await SendToEmailAsync();
        _codeResendButton.Click += async (_, _) => await ResendAsync();
        _codeBackButton.Click += (_, _) =>
        {
            if (_busy) return;
            _step = Step.Email;
            _error = null;
            _passwordNeeded = false;
            _codeField.Text = "";
            _codePasswordField.Text = "";
            RefreshUi();
        };
        _signOutButton.Click += async (_, _) => await SignOutAsync();
        _addBackRow.Children.Add(_addBackIcon);
        _addBackRow.Children.Add(_addBackLabel);
        _addBackButton.Child = _addBackRow;
        _addBackButton.Visibility = Visibility.Collapsed;
        _addBackButton.HorizontalAlignment = HorizontalAlignment.Left;
        _addBackButton.Tapped += (_, _) => CancelAddAccount();

        // Done badge.
        _doneBadgeIcon.SetBrush(Design.Solid(Design.White));
        _doneBadge.Child = _doneBadgeIcon;

        // Step panels.
        _loadingPanel.HorizontalAlignment = HorizontalAlignment.Center;
        _emailPanel.HorizontalAlignment = HorizontalAlignment.Stretch;
        _codePanel.HorizontalAlignment = HorizontalAlignment.Stretch;
        _namePanel.HorizontalAlignment = HorizontalAlignment.Stretch;
        _donePanel.HorizontalAlignment = HorizontalAlignment.Stretch;
        _stepHost.Children.Add(_loadingPanel);
        _stepHost.Children.Add(_emailPanel);
        _stepHost.Children.Add(_codePanel);
        _stepHost.Children.Add(_namePanel);
        _stepHost.Children.Add(_donePanel);

        // Page structure.
        _pageStack.Children.Add(_addBackButton);
        _pageStack.Children.Add(_toggleHost);
        _pageStack.Children.Add(_body);
        _page.Children.Add(_pageStack);
        _scroll.Content = _page;

        Root.Children.Add(_blobLayer);
        Root.Children.Add(_scroll);
        _chatsHost = new Grid { Visibility = Visibility.Collapsed };
        Root.Children.Add(_chatsHost);
    }

    private void SizeAndCenterWindow()
    {
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var dpi = GetDpiForWindow(hwnd);
            if (dpi == 0) dpi = 96;
            var factor = dpi / 96.0;
            var width = (int)Math.Round(1280 * factor);
            var height = (int)Math.Round(860 * factor);
            var workArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
            width = Math.Min(width, Math.Max(400, workArea.Width - 40));
            height = Math.Min(height, Math.Max(400, workArea.Height - 40));
            AppWindow.Resize(new SizeInt32(width, height));
            AppWindow.Move(new PointInt32(
                workArea.X + Math.Max(0, (workArea.Width - width) / 2),
                workArea.Y + Math.Max(0, (workArea.Height - height) / 2)));
        }
        catch
        {
            // Keep the default window size if the display API fails.
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    // Same proportions as the Android screen: two soft blobs behind the content.
    private void LayoutBlobs(double w, double h)
    {
        if (w <= 0 || h <= 0) return;
        const double radiusA = 0.65;
        const double radiusB = 0.72;
        _blobA.Width = _blobA.Height = w * radiusA * 2;
        Canvas.SetLeft(_blobA, w * 0.08 - w * radiusA);
        Canvas.SetTop(_blobA, h * 0.10 - w * radiusA);
        _blobB.Width = _blobB.Height = w * radiusB * 2;
        Canvas.SetLeft(_blobB, w * 0.95 - w * radiusB);
        Canvas.SetTop(_blobB, h * 0.92 - w * radiusB);
    }

    // Compute breakpoints, scale and layout for the current window size.
    private void Relayout()
    {
        if (_viewportW <= 0 || _viewportH <= 0) return;

        _wide = _viewportW >= WideBreakpoint;
        _s = _wide
            ? Math.Clamp(Math.Min(_viewportW / 820.0, _viewportH / 700.0), 1.0, 1.35)
            : 1.0;
        _heroScale = _wide ? _s * 1.3 : 1.0;

        var s = _s;
        var formWidth = _wide ? BaseFormWidth * s : Math.Min(BaseFormWidth, Math.Max(240.0, _viewportW - 52.0));
        var hPad = _wide ? 48 * s : 26.0;
        var vPad = _wide ? 28 * s : 16.0;

        _page.Padding = new Thickness(hPad, vPad, hPad, vPad);
        _page.MinHeight = _viewportH;
        _pageStack.Spacing = _wide ? 18 * s : 14 * s;

        if (_wide)
        {
            _toggleHost.Width = double.NaN;
            _toggleHost.HorizontalAlignment = HorizontalAlignment.Stretch;
        }
        else
        {
            _toggleHost.Width = formWidth;
            _toggleHost.HorizontalAlignment = HorizontalAlignment.Center;
        }

        _compactStack.Children.Clear();
        _wideRight.Children.Clear();
        _wideGrid.Children.Clear();
        _wideGrid.ColumnDefinitions.Clear();
        _body.Children.Clear();

        if (_wide)
        {
            _wideGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _wideGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _wideGrid.ColumnSpacing = 44 * s;

            Grid.SetColumn(_hero, 0);
            _hero.HorizontalAlignment = HorizontalAlignment.Center;
            _hero.VerticalAlignment = VerticalAlignment.Center;
            _wideGrid.Children.Add(_hero);

            _wideRight.Width = formWidth;
            _wideRight.VerticalAlignment = VerticalAlignment.Center;
            _wideRight.Children.Add(_stepHost);
            _wideRight.Children.Add(Gap(26 * s));
            _wideRight.Children.Add(_footer);
            Grid.SetColumn(_wideRight, 1);
            _wideGrid.Children.Add(_wideRight);

            _body.Children.Add(_wideGrid);
        }
        else
        {
            _compactStack.Width = formWidth;
            _hero.HorizontalAlignment = HorizontalAlignment.Center;
            _hero.VerticalAlignment = VerticalAlignment.Center;
            _compactStack.Children.Add(_hero);
            _compactStack.Children.Add(Gap(30 * s));
            _compactStack.Children.Add(_stepHost);
            _compactStack.Children.Add(Gap(26 * s));
            _compactStack.Children.Add(_footer);

            _body.Children.Add(_compactStack);
        }

        BuildPanels(s);
        RefreshUi();
    }

    private void BuildPanels(double s)
    {
        _loadingPanel.Children.Clear();
        _loadingPanel.Children.Add(_loadingSpinner);
        _loadingPanel.Children.Add(Gap(14 * s));
        _loadingPanel.Children.Add(_loadingText);
        _loadingPanel.Children.Add(Gap(10 * s));

        _emailPwdGroup.Children.Clear();
        _emailPwdGroup.Children.Add(Gap(12 * s));
        _emailPwdGroup.Children.Add(_emailPasswordField);
        _emailPwdGroup.Children.Add(Gap(8 * s));
        _emailPwdGroup.Children.Add(_emailPasswordHint);

        _emailErrorGroup.Children.Clear();
        _emailErrorGroup.Children.Add(Gap(10 * s));
        _emailErrorGroup.Children.Add(_emailError);

        _emailPanel.Children.Clear();
        _emailPanel.Children.Add(_emailHeading);
        _emailPanel.Children.Add(Gap(8 * s));
        _emailPanel.Children.Add(_emailSub);
        _emailPanel.Children.Add(Gap(26 * s));
        _emailPanel.Children.Add(_emailField);
        _emailPanel.Children.Add(_emailPwdGroup);
        _emailPanel.Children.Add(_emailErrorGroup);
        _emailPanel.Children.Add(Gap(20 * s));
        _emailPanel.Children.Add(_emailPrimary);

        _codePwdGroup.Children.Clear();
        _codePwdGroup.Children.Add(Gap(12 * s));
        _codePwdGroup.Children.Add(_codePasswordField);
        _codePwdGroup.Children.Add(Gap(8 * s));
        _codePwdGroup.Children.Add(_codePasswordHint);

        _codeErrorGroup.Children.Clear();
        _codeErrorGroup.Children.Add(Gap(10 * s));
        _codeErrorGroup.Children.Add(_codeError);

        _codePanel.Children.Clear();
        _codePanel.Children.Add(_codeHeading);
        _codePanel.Children.Add(Gap(8 * s));
        _codePanel.Children.Add(_codeSub);
        _codePanel.Children.Add(Gap(24 * s));
        _codePanel.Children.Add(_codeField);
        _codePanel.Children.Add(_codePwdGroup);
        _codePanel.Children.Add(_codeErrorGroup);
        _codePanel.Children.Add(Gap(20 * s));
        _codePanel.Children.Add(_codePrimary);
        _codePanel.Children.Add(Gap(10 * s));
        _codePanel.Children.Add(_codeEmailButton);
        _codePanel.Children.Add(_codeResendButton);
        _codePanel.Children.Add(Gap(2 * s));
        _codePanel.Children.Add(_codeBackButton);

        _nameErrorGroup.Children.Clear();
        _nameErrorGroup.Children.Add(Gap(10 * s));
        _nameErrorGroup.Children.Add(_nameError);

        _namePanel.Children.Clear();
        _namePanel.Children.Add(_nameHeading);
        _namePanel.Children.Add(Gap(8 * s));
        _namePanel.Children.Add(_nameSub);
        _namePanel.Children.Add(Gap(24 * s));
        _namePanel.Children.Add(_nameField);
        _namePanel.Children.Add(_nameErrorGroup);
        _namePanel.Children.Add(Gap(20 * s));
        _namePanel.Children.Add(_namePrimary);

        _donePanel.Children.Clear();
        _donePanel.Children.Add(_doneBadge);
        _donePanel.Children.Add(Gap(22 * s));
        _donePanel.Children.Add(_doneHeading);
        _donePanel.Children.Add(Gap(8 * s));
        _donePanel.Children.Add(_doneSub);
        _donePanel.Children.Add(Gap(8 * s));
        _donePanel.Children.Add(_doneNote);
        _donePanel.Children.Add(Gap(26 * s));
        _donePanel.Children.Add(_signOutButton);
    }

    private void ClearErrorOnEdit()
    {
        if (_error == null) return;
        _error = null;
        RefreshUi();
    }

    private void OnCodeChanged()
    {
        var digits = new string(_codeField.Text.Where(char.IsDigit).ToArray());
        if (digits.Length > 6) digits = digits[..6];
        if (digits != _codeField.Text) _codeField.Text = digits;
        if (_error != null)
        {
            _error = null;
            RefreshUi();
        }
    }

    // Colors, sizes and fonts for the current theme, language and scale.
    private void ApplyStyle()
    {
        var p = P;
        var s = _s;
        var heroScale = _heroScale;

        _bgStop1.Color = p.BgTop;
        _bgStop2.Color = p.BgBottom;
        _blobA.Fill = Design.Radial(p.BlobA);
        _blobB.Fill = Design.Radial(p.BlobB);

        // Hero.
        _logo.SetSize(86 * heroScale, 64 * heroScale);
        _titleText.Foreground = Design.Solid(p.Text);
        _titleText.FontSize = 40 * heroScale;
        _titleText.CharacterSpacing = 12;
        _titleText.Margin = new Thickness(0, 10 * heroScale, 0, 0);
        _taglineText.Foreground = Design.Solid(p.Muted);
        _taglineText.FontSize = 14 * heroScale;
        _taglineText.CharacterSpacing = 29;
        _taglineText.Margin = new Thickness(0, 4 * heroScale, 0, 0);

        // Language and theme switches.
        _toggles.Spacing = 8 * s;
        _toggles.HorizontalAlignment = _rtl ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        _langBox.CornerRadius = new CornerRadius(19 * s);
        _langBox.Padding = new Thickness(3 * s);
        _langBox.Background = Design.Solid(p.FieldBg);
        _langBox.BorderBrush = Design.Solid(p.FieldBorder);
        _enChip.CornerRadius = new CornerRadius(15 * s);
        _faChip.CornerRadius = new CornerRadius(15 * s);
        _enChip.Padding = _faChip.Padding = new Thickness(13 * s, 6 * s, 13 * s, 6 * s);
        _enChip.Background = _lang == "en"
            ? Design.HorizontalGradient(p.AccentStart, p.AccentEnd)
            : Design.Solid(Color.FromArgb(0, 0, 0, 0));
        _faChip.Background = _lang == "fa"
            ? Design.HorizontalGradient(p.AccentStart, p.AccentEnd)
            : Design.Solid(Color.FromArgb(0, 0, 0, 0));
        _enLabel.FontSize = 12 * s;
        _faLabel.FontSize = 12 * s;
        _enLabel.Foreground = Design.Solid(_lang == "en" ? Design.White : p.Muted);
        _faLabel.Foreground = Design.Solid(_lang == "fa" ? Design.White : p.Muted);
        _enLabel.FontFamily = Design.Font("en", "semibold");
        _faLabel.FontFamily = Design.Font("fa", "semibold");
        _themeButton.Width = _themeButton.Height = 38 * s;
        _themeButton.CornerRadius = new CornerRadius(19 * s);
        _themeButton.Background = Design.Solid(p.FieldBg);
        _themeButton.BorderBrush = Design.Solid(p.FieldBorder);
        _sunIcon.SetSize(17 * s);
        _moonIcon.SetSize(17 * s);
        _sunIcon.SetBrush(Design.Solid(p.Text));
        _moonIcon.SetBrush(Design.Solid(p.Text));
        _sunIcon.Visibility = _dark ? Visibility.Visible : Visibility.Collapsed;
        _moonIcon.Visibility = _dark ? Visibility.Collapsed : Visibility.Visible;

        // Loading.
        _loadingSpinner.SetSize(28 * s);
        _loadingSpinner.SetBrush(Design.Solid(p.AccentStart));
        _loadingSpinner.IsActive = true;
        _loadingText.Foreground = Design.Solid(p.Muted);
        _loadingText.FontSize = 14 * s;

        // Email step text.
        _emailHeading.Foreground = Design.Solid(p.Text);
        _emailHeading.FontSize = 27 * s;
        _emailSub.Foreground = Design.Solid(p.Muted);
        _emailSub.FontSize = 15 * s;
        _emailError.Foreground = Design.Solid(p.Error);
        _emailError.FontSize = 13 * s;
        _emailPasswordHint.Foreground = Design.Solid(p.Muted);
        _emailPasswordHint.FontSize = 12 * s;
        _emailPasswordHint.Margin = new Thickness(2 * s, 0, 2 * s, 0);
        _emailPasswordHint.TextAlignment = _rtl ? TextAlignment.Right : TextAlignment.Left;

        // Code step text.
        _codeHeading.Foreground = Design.Solid(p.Text);
        _codeHeading.FontSize = 25 * s;
        _codeSub.Foreground = Design.Solid(p.Muted);
        _codeSub.FontSize = 14 * s;
        _codeError.Foreground = Design.Solid(p.Error);
        _codeError.FontSize = 13 * s;
        _codePasswordHint.Foreground = Design.Solid(p.Muted);
        _codePasswordHint.FontSize = 12 * s;
        _codePasswordHint.Margin = new Thickness(2 * s, 0, 2 * s, 0);
        _codePasswordHint.TextAlignment = _rtl ? TextAlignment.Right : TextAlignment.Left;

        // Name step text.
        _nameHeading.Foreground = Design.Solid(p.Text);
        _nameHeading.FontSize = 25 * s;
        _nameSub.Foreground = Design.Solid(p.Muted);
        _nameSub.FontSize = 14 * s;
        _nameError.Foreground = Design.Solid(p.Error);
        _nameError.FontSize = 13 * s;

        // Done step text.
        _doneBadge.Width = _doneBadge.Height = 78 * s;
        _doneBadge.CornerRadius = new CornerRadius(39 * s);
        _doneBadge.Background = Design.DiagonalGradient(p.AccentStart, p.AccentEnd);
        _doneBadgeIcon.SetSize(38 * s);
        _doneHeading.Foreground = Design.Solid(p.Text);
        _doneHeading.FontSize = 27 * s;
        _doneSub.Foreground = Design.Solid(p.Muted);
        _doneSub.FontSize = 15 * s;
        _doneNote.Foreground = Design.Solid(p.Muted);
        _doneNote.FontSize = 13 * s;

        // Back button for add account.
        _addBackButton.Visibility = _addingAccount ? Visibility.Visible : Visibility.Collapsed;
        _addBackButton.Background = Design.Solid(p.FieldBg);
        _addBackButton.BorderBrush = Design.Solid(p.FieldBorder);
        _addBackButton.BorderThickness = new Thickness(1);
        _addBackButton.CornerRadius = new CornerRadius(12 * s);
        _addBackButton.Padding = new Thickness(12 * s, 7 * s, 14 * s, 7 * s);
        _addBackRow.Spacing = 6 * s;
        _addBackIcon.SetSize(16 * s);
        _addBackIcon.SetBrush(Design.Solid(p.Text));
        _addBackLabel.Foreground = Design.Solid(p.Text);
        _addBackLabel.FontSize = 13 * s;
        _addBackLabel.FontWeight = Microsoft.UI.Text.FontWeights.Medium;

        // Footer.
        _footer.Spacing = 7 * s;
        _footerLock.SetSize(15 * s);
        _footerHeart.SetSize(15 * s);
        _footerLock.SetBrush(Design.Solid(p.Muted));
        _footerHeart.SetBrush(Design.Solid(p.AccentStart));
        _footerText.Foreground = Design.Solid(p.Muted);
        _footerText.FontSize = 12 * s;

        // Custom input and button controls.
        _emailField.Apply(p, s, _rtl);
        _emailPasswordField.Apply(p, s, _rtl);
        _codeField.Apply(p, s, _rtl);
        _codePasswordField.Apply(p, s, _rtl);
        _nameField.Apply(p, s, _rtl);
        _emailPrimary.Apply(p, s, _rtl);
        _codePrimary.Apply(p, s, _rtl);
        _namePrimary.Apply(p, s, _rtl);
        _signOutButton.Apply(p, s);
        _codeEmailButton.Apply(p, s);
        _codeResendButton.Apply(p, s);
        _codeBackButton.Apply(p, s);

        ApplyFontsTree();
    }

    // Custom fonts bundled in Assets/Fonts. The Android app uses the same files.
    private void ApplyFontsTree()
    {
        if (Root.XamlRoot == null) return;
        ApplyFonts(Root);
        _enLabel.FontFamily = Design.Font("en", "semibold");
        _faLabel.FontFamily = Design.Font("fa", "semibold");
    }

    private void ApplyFonts(DependencyObject node)
    {
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            switch (child)
            {
                case TextBlock tb when tb.Name != "EnglishLabel" && tb.Name != "PersianLabel":
                    tb.FontFamily = AppFont(Design.WeightKey(tb.FontWeight));
                    break;
                case TextBox box:
                    box.FontFamily = AppFont("regular");
                    break;
                case PasswordBox pbox:
                    pbox.FontFamily = AppFont("regular");
                    break;
            }
            ApplyFonts(child);
        }
    }

    private FontFamily AppFont(string weight) => Design.Font(_lang, weight);

    private void RefreshUi()
    {
        var t = Loc.For(_lang);
        _rtl = _lang == "fa";
        _page.FlowDirection = _rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        _taglineText.Text = t.Tagline;
        _emailHeading.Text = t.WelcomeBack;
        _emailSub.Text = t.SignInSub;
        _emailField.Placeholder = t.EmailLabel;
        _emailPasswordField.Placeholder = t.PasswordLabel;
        _emailPasswordHint.Text = t.NeedPassword;
        _emailPrimary.Label = t.ContinueLabel;
        _emailError.Text = _error ?? "";

        _codeHeading.Text = t.CodeTitle;
        _codeSub.Text = _delivery == "session" ? t.CodeSentSession : string.Format(t.CodeSentEmail, _email);
        _codeField.Placeholder = t.CodeLabel;
        _codePasswordField.Placeholder = t.PasswordLabel;
        _codePasswordHint.Text = t.NeedPassword;
        _codePrimary.Label = t.VerifyBtn;
        _codeEmailButton.Label = t.SendEmail;
        _codeResendButton.Label = _cooldown > 0 ? string.Format(t.ResendIn, _cooldown) : t.Resend;
        _codeBackButton.Label = t.ChangeEmail;
        _codeError.Text = _error ?? "";

        _nameHeading.Text = t.NameTitle;
        _nameSub.Text = t.NameSub;
        _nameField.Placeholder = t.NameLabel;
        _namePrimary.Label = t.ContinueLabel;
        _nameError.Text = _error ?? "";

        _doneHeading.Text = t.DoneTitle;
        _doneSub.Text = string.Format(
            t.SignedInAs,
            !string.IsNullOrWhiteSpace(_userName) ? _userName : (_userEmail ?? ""));
        _doneNote.Text = t.NextNote;
        _signOutButton.Label = t.Logout;

        _loadingText.Text = t.Checking;
        _footerText.Text = t.SafeNote;
        _addBackLabel.Text = t.Back;

        _loadingPanel.Visibility = _step == Step.Loading ? Visibility.Visible : Visibility.Collapsed;
        _emailPanel.Visibility = _step == Step.Email ? Visibility.Visible : Visibility.Collapsed;
        _codePanel.Visibility = _step == Step.Code ? Visibility.Visible : Visibility.Collapsed;
        _namePanel.Visibility = _step == Step.Name ? Visibility.Visible : Visibility.Collapsed;
        _donePanel.Visibility = _step == Step.Done ? Visibility.Visible : Visibility.Collapsed;
        _footer.Visibility = _step == Step.Loading ? Visibility.Collapsed : Visibility.Visible;

        var emailPassword = _passwordNeeded && _step == Step.Email;
        var codePassword = _passwordNeeded && _step == Step.Code;
        _emailPwdGroup.Visibility = emailPassword ? Visibility.Visible : Visibility.Collapsed;
        _codePwdGroup.Visibility = codePassword ? Visibility.Visible : Visibility.Collapsed;

        _emailErrorGroup.Visibility = _error != null && _step == Step.Email ? Visibility.Visible : Visibility.Collapsed;
        _codeErrorGroup.Visibility = _error != null && _step == Step.Code ? Visibility.Visible : Visibility.Collapsed;
        _nameErrorGroup.Visibility = _error != null && _step == Step.Name ? Visibility.Visible : Visibility.Collapsed;

        var sessionDelivery = _delivery == "session";
        _codeEmailButton.Visibility = sessionDelivery ? Visibility.Visible : Visibility.Collapsed;
        _codeResendButton.Visibility = sessionDelivery ? Visibility.Collapsed : Visibility.Visible;

        _emailPrimary.IsBusy = _busy;
        _codePrimary.IsBusy = _busy;
        _namePrimary.IsBusy = _busy;
        _emailPrimary.Enabled = !_busy;
        _codePrimary.Enabled = !_busy;
        _namePrimary.Enabled = !_busy;
        _codeResendButton.Enabled = !_busy && _cooldown == 0;
        _codeEmailButton.Enabled = !_busy;
        _codeBackButton.Enabled = !_busy;
        _signOutButton.Enabled = !_busy;

        // Chats page replaces the sign-in page when the account is ready.
        var showChats = _step == Step.Done && !string.IsNullOrEmpty(_token) && !_addingAccount;
        if (_chatsHost != null)
        {
            if (showChats)
            {
                if (_chats == null)
                {
                    _chats = new ChatsView(_api, _store, () => _ = SignOutAsync(), StartAddAccount, SwitchAccount);
                    _chatsHost.Children.Add(_chats);
                }
                _chatsHost.Visibility = Visibility.Visible;
                _blobLayer.Visibility = Visibility.Collapsed;
                _scroll.Visibility = Visibility.Collapsed;
                _chats.SetSession(_token, _lang, _dark, _userName, _userEmail);
            }
            else
            {
                _chatsHost.Visibility = Visibility.Collapsed;
                _blobLayer.Visibility = Visibility.Visible;
                _scroll.Visibility = Visibility.Visible;
                _chats?.StopSession();
            }
        }

        ApplyStyle();
    }

    private string Describe(ApiException ex)
    {
        var t = Loc.For(_lang);
        switch (ex.Code)
        {
            case "email_code_password_required":
                _passwordNeeded = true;
                return t.NeedPassword;
            case "password_incorrect":
                _passwordNeeded = true;
                return t.WrongPassword;
            case "code_cooldown":
                return string.Format(t.WaitSeconds, ex.RetryAfter ?? 60);
            case "too_many_codes":
                return t.TooManyCodes;
            case "email_send_failed":
                return t.EmailFailed;
            case "rate_limited":
                return t.RateLimited;
            case "network":
                return t.NetworkError;
            case "api_key_required":
            case "client_not_allowed":
            case "api_not_configured":
                return t.KeyError;
            default:
                return ex.ServerMessage switch
                {
                    "The code is not correct." => t.WrongCode,
                    "Too many attempts. Request a new code." => t.TooManyAttempts,
                    "This code is invalid or expired. Request a new one." => t.CodeExpired,
                    "An account with this email already exists." => t.GenericError,
                    "No account with this email." => t.GenericError,
                    "You are already logged in." => t.GenericError,
                    "We could not send the code email. Please try again." => t.GenericError,
                    _ => string.IsNullOrWhiteSpace(ex.ServerMessage) ? t.GenericError : ex.ServerMessage,
                };
        }
    }

    private void StartCooldown()
    {
        _cooldown = 60;
        if (!_timer.IsEnabled) _timer.Start();
    }

    private Task RestoreSessionAsync()
    {
        if (string.IsNullOrEmpty(_token))
        {
            _step = Step.Email;
        }
        else
        {
            _userEmail = _store.Email ?? _userEmail;
            _userName = _store.DisplayName ?? _userName;
            _step = Step.Done;
        }
        RefreshUi();
        return Task.CompletedTask;
    }

    private async Task StartAsync()
    {
        if (_busy) return;
        var t = Loc.For(_lang);
        var clean = _emailField.Text.Trim();
        if (!EmailPattern.IsMatch(clean))
        {
            _error = t.InvalidEmail;
            RefreshUi();
            return;
        }
        var password = _passwordNeeded ? _emailPasswordField.Text : "";
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var delivery = _passwordNeeded && !string.IsNullOrEmpty(password) ? "email" : null;
            var result = await _api.StartAsync(clean, delivery, password);
            _email = clean;
            _delivery = result.DeliveredTo;
            _codeField.Text = "";
            _emailPasswordField.Text = "";
            _codePasswordField.Text = "";
            _passwordNeeded = false;
            _step = Step.Code;
            if (!_addingAccount) _store.Email = clean;
            StartCooldown();
        }
        catch (ApiException ex)
        {
            _error = Describe(ex);
        }
        finally
        {
            _busy = false;
            RefreshUi();
        }
    }

    private async Task ResendAsync()
    {
        if (_busy) return;
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var result = await _api.ResendAsync(_email);
            _delivery = result.DeliveredTo;
            StartCooldown();
        }
        catch (ApiException ex)
        {
            _error = Describe(ex);
        }
        finally
        {
            _busy = false;
            RefreshUi();
        }
    }

    private async Task SendToEmailAsync()
    {
        if (_busy) return;
        var password = _codePasswordField.Text;
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var result = await _api.ResendAsync(_email, "email", password);
            _delivery = result.DeliveredTo;
            _codePasswordField.Text = "";
            _passwordNeeded = false;
            StartCooldown();
        }
        catch (ApiException ex)
        {
            _error = Describe(ex);
        }
        finally
        {
            _busy = false;
            RefreshUi();
        }
    }

    private async Task VerifyAsync()
    {
        if (_busy) return;
        var t = Loc.For(_lang);
        var cleanCode = new string((_codeField.Text ?? "").Where(char.IsDigit).ToArray());
        if (cleanCode.Length != 6)
        {
            _error = t.SixDigits;
            RefreshUi();
            return;
        }
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var result = await _api.VerifyAsync(_email, cleanCode);
            if (_addingAccount)
            {
                _pendingToken = result.Token;
                _pendingEmail = result.User.Email ?? _email;
                _pendingName = result.User.DisplayName;
                if (string.IsNullOrWhiteSpace(result.User.DisplayName))
                {
                    _nameField.Text = "";
                    _step = Step.Name;
                }
                else
                {
                    CompleteAddAccount();
                }
            }
            else
            {
                _token = result.Token;
                _userEmail = result.User.Email ?? _email;
                _userName = result.User.DisplayName;
                _store.AddAccount(result.Token, _userEmail ?? _email, _userName);
                if (string.IsNullOrWhiteSpace(result.User.DisplayName))
                {
                    _nameField.Text = "";
                    _step = Step.Name;
                }
                else
                {
                    _step = Step.Done;
                }
            }
        }
        catch (ApiException ex)
        {
            _error = Describe(ex);
        }
        finally
        {
            _busy = false;
            RefreshUi();
        }
    }

    private async Task SaveNameAsync()
    {
        var currentToken = _addingAccount ? _pendingToken : _token;
        if (_busy || string.IsNullOrEmpty(currentToken)) return;
        var t = Loc.For(_lang);
        var clean = _nameField.Text.Trim();
        if (clean.Length < 2)
        {
            _error = t.NameTooShort;
            RefreshUi();
            return;
        }
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var user = await _api.SetDisplayNameAsync(currentToken!, clean);
            var savedName = user.DisplayName ?? clean;
            if (_addingAccount)
            {
                _pendingName = savedName;
                CompleteAddAccount();
            }
            else
            {
                _userName = savedName;
                _store.AddAccount(currentToken!, _userEmail ?? _email, savedName);
                _step = Step.Done;
            }
        }
        catch (ApiException ex)
        {
            _error = Describe(ex);
        }
        finally
        {
            _busy = false;
            RefreshUi();
        }
    }

    private void StartAddAccount()
    {
        if (_busy) return;
        _addingAccount = true;
        _pendingToken = null;
        _pendingEmail = null;
        _pendingName = null;
        _email = "";
        _emailField.Text = "";
        _codeField.Text = "";
        _emailPasswordField.Text = "";
        _codePasswordField.Text = "";
        _nameField.Text = "";
        _delivery = "email";
        _passwordNeeded = false;
        _error = null;
        _step = Step.Email;
        RefreshUi();
    }

    private void CancelAddAccount()
    {
        if (_busy) return;
        _addingAccount = false;
        _pendingToken = null;
        _pendingEmail = null;
        _pendingName = null;
        _error = null;
        _passwordNeeded = false;
        _codeField.Text = "";
        _codePasswordField.Text = "";
        _emailPasswordField.Text = "";
        _email = _userEmail ?? "";
        _emailField.Text = _email;
        _step = string.IsNullOrEmpty(_token) ? Step.Email : Step.Done;
        RefreshUi();
    }

    private void CompleteAddAccount()
    {
        if (string.IsNullOrEmpty(_pendingToken)) return;
        _store.AddAccount(_pendingToken!, _pendingEmail ?? "", _pendingName);
        _token = _pendingToken!;
        _userEmail = _pendingEmail;
        _userName = _pendingName;
        _email = _userEmail ?? "";
        _addingAccount = false;
        _pendingToken = null;
        _pendingEmail = null;
        _pendingName = null;
        _error = null;
        _step = Step.Done;
        RefreshUi();
    }

    private void SwitchAccount(string email)
    {
        if (_busy || _addingAccount) return;
        if (!_store.SwitchAccount(email)) return;
        _token = _store.Token ?? "";
        _userEmail = _store.Email;
        _userName = _store.DisplayName;
        _email = _userEmail ?? "";
        _step = Step.Done;
        RefreshUi();
    }

    private async Task SignOutAsync()
    {
        if (_busy) return;
        _busy = true;
        RefreshUi();
        if (!string.IsNullOrEmpty(_token)) await _api.LogoutAsync(_token);
        _token = "";
        _userName = null;
        _userEmail = null;
        _email = "";
        _addingAccount = false;
        _pendingToken = null;
        _pendingEmail = null;
        _pendingName = null;
        _passwordNeeded = false;
        _error = null;
        _emailField.Text = "";
        _codeField.Text = "";
        _emailPasswordField.Text = "";
        _codePasswordField.Text = "";
        _nameField.Text = "";
        _store.ClearSession();
        _step = Step.Email;
        _busy = false;
        RefreshUi();
    }
}
