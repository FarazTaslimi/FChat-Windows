using System.Text.RegularExpressions;
using FChat.Windows.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.System;
using Windows.UI;
using Windows.UI.Text;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace FChat.Windows;

public sealed partial class MainWindow : Window
{
    private enum Step { Loading, Email, Code, Name, Done }

    private static readonly Regex EmailPattern = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$");

    private static readonly Color Transparent = Color.FromArgb(0, 0, 0, 0);
    private static readonly Color White = C(0xFFFFFFFF);

    private sealed class Palette
    {
        public Color BgTop, BgBottom, BlobA, BlobB, Text, Muted, FieldBg, FieldBorder, Outline, Error;
    }

    private static readonly Palette Dark = new()
    {
        BgTop = C(0xFF0D0926),
        BgBottom = C(0xFF070512),
        BlobA = C(0x995B3FD6),
        BlobB = C(0x802A4BD7),
        Text = C(0xFFFFFFFF),
        Muted = C(0xFFA9A6C4),
        FieldBg = C(0xCC161331),
        FieldBorder = C(0xFF35315E),
        Outline = C(0xFF4B4775),
        Error = C(0xFFFF7A90),
    };

    private static readonly Palette Light = new()
    {
        BgTop = C(0xFFF7F5FF),
        BgBottom = C(0xFFEAE7FB),
        BlobA = C(0x99B39DFF),
        BlobB = C(0x80A5C2FF),
        Text = C(0xFF17132B),
        Muted = C(0xFF625E7E),
        FieldBg = C(0xE6FFFFFF),
        FieldBorder = C(0xFFD6D0EF),
        Outline = C(0xFFB9B2DB),
        Error = C(0xFFC0324A),
    };

    private readonly Api _api = new();
    private readonly AppStore _store = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    private Step _step = Step.Email;
    private bool _dark = true;
    private string _lang = "en";
    private bool _busy;
    private bool _signupMode;
    private bool _passwordNeeded;
    private string _delivery = "email";
    private string _email = "";
    private string _token = "";
    private string? _userEmail;
    private string? _userName;
    private string? _error;
    private int _cooldown;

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

        try
        {
            var workArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
            const int width = 1080;
            const int height = 800;
            AppWindow.Resize(new SizeInt32(width, height));
            AppWindow.Move(new PointInt32(
                workArea.X + Math.Max(0, (workArea.Width - width) / 2),
                workArea.Y + Math.Max(0, (workArea.Height - height) / 2)));
        }
        catch
        {
            // Keep the default window size if the display API fails.
        }

        Root.SizeChanged += (_, args) =>
        {
            PageContent.MinHeight = Math.Max(640, args.NewSize.Height);
            LayoutBlobs(args.NewSize.Width, args.NewSize.Height);
        };
        Root.Loaded += async (_, _) =>
        {
            ApplyFonts(Root);
            LayoutBlobs(Root.ActualWidth, Root.ActualHeight);
            await RestoreSessionAsync();
        };
        _timer.Tick += (_, _) =>
        {
            if (_cooldown > 0) _cooldown--;
            if (_cooldown <= 0) _timer.Stop();
            RefreshUi();
        };

        ApplyTheme();
        RefreshUi();
    }

    private Palette P => _dark ? Dark : Light;

    // Same proportions as the Android screen: two soft blobs behind the content.
    private void LayoutBlobs(double w, double h)
    {
        if (w <= 0 || h <= 0) return;
        const double radiusA = 0.65;
        const double radiusB = 0.72;
        BlobA.Width = BlobA.Height = w * radiusA * 2;
        Canvas.SetLeft(BlobA, w * 0.08 - w * radiusA);
        Canvas.SetTop(BlobA, h * 0.10 - w * radiusA);
        BlobB.Width = BlobB.Height = w * radiusB * 2;
        Canvas.SetLeft(BlobB, w * 0.95 - w * radiusB);
        Canvas.SetTop(BlobB, h * 0.92 - w * radiusB);
    }

    // Custom fonts in Assets/Fonts (same files as the Android app).
    private void ApplyFonts(DependencyObject node)
    {
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            switch (child)
            {
                case TextBlock tb when tb.Name != "EnglishLabel" && tb.Name != "PersianLabel":
                    tb.FontFamily = AppFont(WeightKey(tb.FontWeight));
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

    private static string WeightKey(FontWeight weight)
    {
        if (weight.Weight == FontWeights.ExtraBold.Weight) return "extrabold";
        if (weight.Weight == FontWeights.Bold.Weight) return "bold";
        if (weight.Weight == FontWeights.SemiBold.Weight) return "semibold";
        if (weight.Weight == FontWeights.Medium.Weight) return "medium";
        return "regular";
    }

    private FontFamily AppFont(string weight) => _lang == "fa"
        ? new FontFamily($"ms-appx:///Assets/Fonts/vazirmatn_{weight}.ttf#Vazirmatn")
        : new FontFamily($"ms-appx:///Assets/Fonts/inter_{weight}.ttf#Inter");

    private static Color C(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    private static Color WithAlpha(Color color, double alpha) =>
        Color.FromArgb((byte)(255 * alpha), color.R, color.G, color.B);

    private static SolidColorBrush Solid(Color color) => new(color);

    private static RadialGradientBrush Radial(Color color)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop { Color = color, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = Color.FromArgb(0, color.R, color.G, color.B), Offset = 1 });
        return brush;
    }

    private static LinearGradientBrush AccentBrush()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = new global::Windows.Foundation.Point(1, 0),
        };
        brush.GradientStops.Add(new GradientStop { Color = C(0xFF8B5CF6), Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = C(0xFF3B82F6), Offset = 1 });
        return brush;
    }

    private void ApplyTheme()
    {
        Root.RequestedTheme = _dark ? ElementTheme.Dark : ElementTheme.Light;
        var p = P;

        BgStop1.Color = p.BgTop;
        BgStop2.Color = p.BgBottom;
        BlobA.Fill = Radial(p.BlobA);
        BlobB.Fill = Radial(p.BlobB);

        TitleText.Foreground = Solid(p.Text);
        TaglineText.Foreground = Solid(p.Muted);
        LoadingText.Foreground = Solid(p.Muted);
        LoadingRing.Foreground = Solid(C(0xFF8B5CF6));

        EmailHeading.Foreground = Solid(p.Text);
        CodeHeading.Foreground = Solid(p.Text);
        NameHeading.Foreground = Solid(p.Text);
        DoneHeading.Foreground = Solid(p.Text);
        EmailSub.Foreground = Solid(p.Muted);
        CodeSub.Foreground = Solid(p.Muted);
        NameSub.Foreground = Solid(p.Muted);
        DoneSub.Foreground = Solid(p.Muted);
        DoneNote.Foreground = Solid(p.Muted);
        DoneBadgeIcon.Stroke = Solid(White);

        EmailError.Foreground = Solid(p.Error);
        CodeError.Foreground = Solid(p.Error);
        NameError.Foreground = Solid(p.Error);
        EmailPasswordHint.Foreground = Solid(p.Muted);
        CodePasswordHint.Foreground = Solid(p.Muted);
        EmailOrText.Foreground = Solid(p.Muted);
        EmailOrLine1.Fill = Solid(WithAlpha(p.Outline, 0.55));
        EmailOrLine2.Fill = Solid(WithAlpha(p.Outline, 0.55));

        FooterText.Foreground = Solid(p.Muted);
        FooterLock.Stroke = Solid(p.Muted);
        FooterHeart.Stroke = Solid(C(0xFF8B5CF6));

        LangBox.Background = Solid(p.FieldBg);
        LangBox.BorderBrush = Solid(p.FieldBorder);
        ThemeButton.Background = Solid(p.FieldBg);
        ThemeButton.BorderBrush = Solid(p.FieldBorder);
        ThemeSun.Stroke = Solid(p.Text);
        ThemeMoon.Stroke = Solid(p.Text);

        StyleField(EmailFieldBox, EmailFieldIcon, EmailInput, p);
        StyleField(EmailPasswordBox, EmailPasswordIcon, EmailPasswordInput, p);
        StyleField(CodeFieldBox, CodeFieldIcon, CodeInput, p);
        StyleField(CodePasswordBox, CodePasswordIcon, CodePasswordInput, p);
        StyleField(NameFieldBox, NameFieldIcon, NameInput, p);

        EmailSecondary.Background = Solid(Transparent);
        EmailSecondary.BorderBrush = Solid(p.Outline);
        EmailSecondaryLabel.Foreground = Solid(p.Text);
        EmailSecondaryIcon.Stroke = Solid(p.Text);

        SignOutButton.Background = Solid(Transparent);
        SignOutButton.BorderBrush = Solid(p.Outline);
        SignOutLabel.Foreground = Solid(p.Text);
        SignOutIcon.Stroke = Solid(p.Text);

        CodeEmailButton.Background = Solid(Transparent);
        CodeResendButton.Background = Solid(Transparent);
        CodeBackButton.Background = Solid(Transparent);
        CodeEmailLabel.Foreground = Solid(p.Muted);
        CodeResendLabel.Foreground = Solid(p.Muted);
        CodeBackLabel.Foreground = Solid(p.Muted);
    }

    private void StyleField(Border box, Path icon, Control input, Palette p)
    {
        box.Background = Solid(p.FieldBg);
        box.BorderBrush = Solid(p.FieldBorder);
        icon.Stroke = Solid(p.Muted);
        input.Foreground = Solid(p.Text);
        if (input is TextBox textBox) textBox.PlaceholderForeground = Solid(p.Muted);
        if (input is PasswordBox passwordBox) passwordBox.PlaceholderForeground = Solid(p.Muted);
    }

    private void RefreshUi()
    {
        var t = Loc.For(_lang);
        var rtl = _lang == "fa";
        PageContent.FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var p = P;

        EmailPrimaryArrow.RenderTransform = rtl
            ? new ScaleTransform { ScaleX = -1, CenterX = 12, CenterY = 12 }
            : null;

        TaglineText.Text = t.Tagline;
        EmailHeading.Text = _signupMode ? t.CreateTitle : t.WelcomeBack;
        EmailSub.Text = _signupMode ? t.CreateSub : t.SignInSub;
        EmailInput.PlaceholderText = t.EmailLabel;
        EmailPasswordInput.PlaceholderText = t.PasswordLabel;
        EmailPasswordHint.Text = t.NeedPassword;
        EmailPrimaryLabel.Text = t.ContinueLabel;
        EmailOrText.Text = t.OrLabel;
        EmailSecondaryLabel.Text = _signupMode ? t.SignInBtn : t.CreateBtn;
        EmailError.Text = _error ?? "";

        CodeHeading.Text = t.CodeTitle;
        CodeSub.Text = _delivery == "session" ? t.CodeSentSession : string.Format(t.CodeSentEmail, _email);
        CodeInput.PlaceholderText = t.CodeLabel;
        CodePasswordInput.PlaceholderText = t.PasswordLabel;
        CodePasswordHint.Text = t.NeedPassword;
        CodePrimaryLabel.Text = t.VerifyBtn;
        CodeEmailLabel.Text = t.SendEmail;
        CodeResendLabel.Text = _cooldown > 0 ? string.Format(t.ResendIn, _cooldown) : t.Resend;
        CodeBackLabel.Text = t.ChangeEmail;
        CodeError.Text = _error ?? "";

        NameHeading.Text = t.NameTitle;
        NameSub.Text = t.NameSub;
        NameInput.PlaceholderText = t.NameLabel;
        NamePrimaryLabel.Text = t.ContinueLabel;
        NameError.Text = _error ?? "";

        DoneHeading.Text = t.DoneTitle;
        DoneSub.Text = string.Format(
            t.SignedInAs,
            !string.IsNullOrWhiteSpace(_userName) ? _userName : (_userEmail ?? ""));
        DoneNote.Text = t.NextNote;
        SignOutLabel.Text = t.Logout;

        LoadingText.Text = t.Checking;
        FooterText.Text = t.SafeNote;

        EmailPanel.Visibility = _step == Step.Email ? Visibility.Visible : Visibility.Collapsed;
        CodePanel.Visibility = _step == Step.Code ? Visibility.Visible : Visibility.Collapsed;
        NamePanel.Visibility = _step == Step.Name ? Visibility.Visible : Visibility.Collapsed;
        DonePanel.Visibility = _step == Step.Done ? Visibility.Visible : Visibility.Collapsed;
        LoadingPanel.Visibility = _step == Step.Loading ? Visibility.Visible : Visibility.Collapsed;
        FooterPanel.Visibility = _step == Step.Loading ? Visibility.Collapsed : Visibility.Visible;

        var emailPassword = _passwordNeeded && _step == Step.Email;
        var codePassword = _passwordNeeded && _step == Step.Code;
        EmailPasswordBox.Visibility = emailPassword ? Visibility.Visible : Visibility.Collapsed;
        EmailPasswordHint.Visibility = EmailPasswordBox.Visibility;
        CodePasswordBox.Visibility = codePassword ? Visibility.Visible : Visibility.Collapsed;
        CodePasswordHint.Visibility = CodePasswordBox.Visibility;

        EmailError.Visibility = _error != null && _step == Step.Email ? Visibility.Visible : Visibility.Collapsed;
        CodeError.Visibility = _error != null && _step == Step.Code ? Visibility.Visible : Visibility.Collapsed;
        NameError.Visibility = _error != null && _step == Step.Name ? Visibility.Visible : Visibility.Collapsed;

        var sessionDelivery = _delivery == "session";
        CodeEmailButton.Visibility = sessionDelivery ? Visibility.Visible : Visibility.Collapsed;
        CodeResendButton.Visibility = sessionDelivery ? Visibility.Collapsed : Visibility.Visible;

        var primaryOpacity = _busy ? 0.6 : 1.0;
        EmailPrimary.Opacity = primaryOpacity;
        CodePrimary.Opacity = primaryOpacity;
        NamePrimary.Opacity = primaryOpacity;

        EmailSecondary.IsEnabled = !_busy;
        CodeResendButton.IsEnabled = !_busy && _cooldown == 0;
        CodeEmailButton.IsEnabled = !_busy;
        CodeBackButton.IsEnabled = !_busy;
        SignOutButton.IsEnabled = !_busy;
        EmailInput.IsEnabled = !_busy;
        EmailPasswordInput.IsEnabled = !_busy;
        CodeInput.IsEnabled = !_busy;
        CodePasswordInput.IsEnabled = !_busy;
        NameInput.IsEnabled = !_busy;

        EnglishButton.Background = _lang == "en" ? AccentBrush() : Solid(Transparent);
        PersianButton.Background = _lang == "fa" ? AccentBrush() : Solid(Transparent);
        EnglishLabel.Foreground = Solid(_lang == "en" ? White : p.Muted);
        PersianLabel.Foreground = Solid(_lang == "fa" ? White : p.Muted);
        ThemeSun.Visibility = _dark ? Visibility.Visible : Visibility.Collapsed;
        ThemeMoon.Visibility = _dark ? Visibility.Collapsed : Visibility.Visible;

        if (Root.XamlRoot != null) ApplyFonts(Root);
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
            case "rate_limited":
                return t.RateLimited;
            case "network":
                return t.NetworkError;
            case "api_key_required":
            case "client_not_allowed":
            case "api_not_configured":
                return t.KeyError;
            default:
                if (ex.ServerMessage == "The code is not correct.") return t.WrongCode;
                return string.IsNullOrWhiteSpace(ex.ServerMessage) ? t.GenericError : ex.ServerMessage;
        }
    }

    private void StartCooldown()
    {
        _cooldown = 60;
        if (!_timer.IsEnabled) _timer.Start();
    }

    private async Task RestoreSessionAsync()
    {
        if (string.IsNullOrEmpty(_token))
        {
            _step = Step.Email;
            RefreshUi();
            return;
        }
        _step = Step.Loading;
        RefreshUi();
        try
        {
            var user = await _api.MeAsync(_token);
            _userEmail = user.Email ?? _store.Email;
            _userName = user.DisplayName;
            _step = string.IsNullOrWhiteSpace(user.DisplayName) ? Step.Name : Step.Done;
        }
        catch (ApiException ex)
        {
            if (ex.Code == "network")
            {
                _userEmail = _store.Email;
                _userName = _store.DisplayName;
                _step = string.IsNullOrWhiteSpace(_userName) ? Step.Email : Step.Done;
            }
            else
            {
                _store.ClearSession();
                _token = "";
                _step = Step.Email;
            }
        }
        RefreshUi();
    }

    private async Task StartAsync()
    {
        if (_busy) return;
        var t = Loc.For(_lang);
        var clean = EmailInput.Text.Trim();
        if (!EmailPattern.IsMatch(clean))
        {
            _error = t.InvalidEmail;
            RefreshUi();
            return;
        }
        var password = _passwordNeeded ? EmailPasswordInput.Password : "";
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var delivery = _passwordNeeded && !string.IsNullOrEmpty(password) ? "email" : null;
            var result = await _api.StartAsync(clean, delivery, password);
            _email = clean;
            _delivery = result.DeliveredTo;
            CodeInput.Text = "";
            EmailPasswordInput.Password = "";
            CodePasswordInput.Password = "";
            _passwordNeeded = false;
            _step = Step.Code;
            _store.Email = clean;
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
        var password = CodePasswordInput.Password;
        _busy = true;
        _error = null;
        RefreshUi();
        try
        {
            var result = await _api.ResendAsync(_email, "email", password);
            _delivery = result.DeliveredTo;
            CodePasswordInput.Password = "";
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
        var cleanCode = new string((CodeInput.Text ?? "").Where(char.IsDigit).ToArray());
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
            _token = result.Token;
            _userEmail = result.User.Email ?? _email;
            _userName = result.User.DisplayName;
            _store.Token = result.Token;
            _store.Email = _userEmail;
            _store.DisplayName = _userName;
            if (string.IsNullOrWhiteSpace(result.User.DisplayName))
            {
                NameInput.Text = "";
                _step = Step.Name;
            }
            else
            {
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

    private async Task SaveNameAsync()
    {
        if (_busy || string.IsNullOrEmpty(_token)) return;
        var t = Loc.For(_lang);
        var clean = NameInput.Text.Trim();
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
            var user = await _api.SetDisplayNameAsync(_token, clean);
            _userName = user.DisplayName ?? clean;
            _store.DisplayName = _userName;
            _step = Step.Done;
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
        _passwordNeeded = false;
        _error = null;
        EmailInput.Text = "";
        CodeInput.Text = "";
        EmailPasswordInput.Password = "";
        CodePasswordInput.Password = "";
        NameInput.Text = "";
        _store.ClearSession();
        _step = Step.Email;
        _signupMode = false;
        _busy = false;
        RefreshUi();
    }

    private void EnglishButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lang == "en") return;
        _lang = "en";
        _store.Lang = "en";
        RefreshUi();
    }

    private void PersianButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lang == "fa") return;
        _lang = "fa";
        _store.Lang = "fa";
        RefreshUi();
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        _dark = !_dark;
        _store.Dark = _dark;
        ApplyTheme();
        RefreshUi();
    }

    private async void EmailPrimary_Tapped(object sender, TappedRoutedEventArgs e) => await StartAsync();

    private async void EmailInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        await StartAsync();
    }

    private async void EmailPasswordInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        await StartAsync();
    }

    private void EmailSecondary_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _signupMode = !_signupMode;
        _passwordNeeded = false;
        _error = null;
        EmailPasswordInput.Password = "";
        RefreshUi();
    }

    private async void CodePrimary_Tapped(object sender, TappedRoutedEventArgs e) => await VerifyAsync();

    private void CodeInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        var digits = new string((CodeInput.Text ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length > 6) digits = digits[..6];
        if (digits != CodeInput.Text)
        {
            CodeInput.Text = digits;
            CodeInput.SelectionStart = digits.Length;
        }
        if (_error != null)
        {
            _error = null;
            RefreshUi();
        }
    }

    private async void CodeInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        await VerifyAsync();
    }

    private async void CodePasswordInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        await SendToEmailAsync();
    }

    private async void CodeResendButton_Click(object sender, RoutedEventArgs e) => await ResendAsync();

    private async void CodeEmailButton_Click(object sender, RoutedEventArgs e) => await SendToEmailAsync();

    private void CodeBackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _step = Step.Email;
        _error = null;
        _passwordNeeded = false;
        CodeInput.Text = "";
        CodePasswordInput.Password = "";
        RefreshUi();
    }

    private async void NamePrimary_Tapped(object sender, TappedRoutedEventArgs e) => await SaveNameAsync();

    private async void NameInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        await SaveNameAsync();
    }

    private async void SignOutButton_Click(object sender, RoutedEventArgs e) => await SignOutAsync();
}
