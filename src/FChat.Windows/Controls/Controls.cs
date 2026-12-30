using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace FChat.Windows.Controls;

/// <summary>Custom icon. Uses the same Lucide path data as the Android drawables.</summary>
public sealed class Icon : UserControl
{
    private readonly Path _shape;
    private readonly Viewbox _view;

    public Icon(string data, double strokeThickness = 2, double viewWidth = 24, double viewHeight = 24)
    {
        var w = viewWidth.ToString(CultureInfo.InvariantCulture);
        var h = viewHeight.ToString(CultureInfo.InvariantCulture);
        var t = strokeThickness.ToString(CultureInfo.InvariantCulture);
        var xaml =
            $"<Canvas xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='{w}' Height='{h}'>" +
            $"<Path Data='{data}' StrokeThickness='{t}' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' />" +
            "</Canvas>";
        var canvas = (Canvas)XamlReader.Load(xaml);
        _shape = (Path)canvas.Children[0];
        _view = new Viewbox
        {
            Child = canvas,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        Content = _view;
        IsHitTestVisible = false;
        IsTabStop = false;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
    }

    public Path Shape => _shape;

    public void SetSize(double size)
    {
        Width = size;
        Height = size;
    }

    public void SetSize(double width, double height)
    {
        Width = width;
        Height = height;
    }

    public void SetBrush(Brush brush) => _shape.Stroke = brush;
}

/// <summary>Rotating arc spinner. Same shape as the Android spinner.</summary>
public sealed class BusySpinner : UserControl
{
    private readonly Canvas _canvas = new() { Width = 24, Height = 24 };
    private readonly Path _arc;
    private readonly RotateTransform _rotate = new();
    private DispatcherQueueTimer? _timer;
    private bool _active;

    public BusySpinner()
    {
        IsHitTestVisible = false;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        var center = new Point(12, 12);
        var figure = new PathFigure
        {
            StartPoint = OnCircle(center, 9, -90),
            IsClosed = false,
        };
        figure.Segments.Add(new ArcSegment
        {
            Point = OnCircle(center, 9, 200),
            Size = new Size(9, 9),
            IsLargeArc = true,
            SweepDirection = SweepDirection.Clockwise,
        });
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);

        _arc = new Path
        {
            Data = geometry,
            StrokeThickness = 2.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
        };
        _canvas.Children.Add(_arc);
        _canvas.RenderTransform = _rotate;
        _canvas.RenderTransformOrigin = new Point(0.5, 0.5);
        Content = _canvas;

        Loaded += (_, _) => EnsureTimer();
        Unloaded += (_, _) => _timer?.Stop();
    }

    public bool IsActive
    {
        get => _active;
        set
        {
            _active = value;
            if (_active) EnsureTimer();
            else _timer?.Stop();
        }
    }

    public void SetSize(double size)
    {
        Width = size;
        Height = size;
    }

    public void SetBrush(Brush brush) => _arc.Stroke = brush;

    private static Point OnCircle(Point center, double radius, double degrees)
    {
        var rad = degrees * Math.PI / 180.0;
        return new Point(center.X + radius * Math.Cos(rad), center.Y + radius * Math.Sin(rad));
    }

    private void EnsureTimer()
    {
        if (_timer == null)
        {
            _timer = DispatcherQueue.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(16);
            _timer.IsRepeating = true;
            _timer.Tick += (_, _) =>
            {
                if (!_active) return;
                _rotate.Angle = (_rotate.Angle + 6.4) % 360;
            };
        }
        if (_active && !_timer.IsRunning) _timer.Start();
    }
}

/// <summary>Text field built from scratch: rounded box, leading icon, custom focus border.</summary>
public sealed class ThemedField : UserControl
{
    private readonly Border _box = new();
    private readonly Grid _inner = new();
    private readonly Grid _inputHost = new();
    private readonly Icon _icon;
    private readonly TextBox _textBox = new();
    private readonly PasswordBox _passwordBox = new();
    private readonly TextBlock _placeholder = new();
    private Palette _p = Design.Dark;
    private bool _password;
    private bool _focused;
    private readonly bool _center;

    public event EventHandler? ValueChanged;
    public event EventHandler? Submitted;

    public ThemedField(string iconData, bool center = false)
    {
        _center = center;
        IsTabStop = false;
        UseSystemFocusVisuals = false;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;

        _icon = new Icon(iconData);
        _placeholder = new TextBlock
        {
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
        };

        _textBox = new TextBox
        {
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            Padding = new Thickness(0),
            MinHeight = 0,
            MinWidth = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            UseSystemFocusVisuals = false,
            IsSpellCheckEnabled = false,
        };
        _passwordBox = new PasswordBox
        {
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            Padding = new Thickness(0),
            MinHeight = 0,
            MinWidth = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            UseSystemFocusVisuals = false,
            PasswordRevealMode = PasswordRevealMode.Hidden,
            Visibility = Visibility.Collapsed,
        };

        _textBox.TextChanged += (_, _) =>
        {
            UpdatePlaceholder();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        };
        _passwordBox.PasswordChanged += (_, _) =>
        {
            UpdatePlaceholder();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        };

        _textBox.GotFocus += (_, _) => { _focused = true; UpdateBorder(); };
        _textBox.LostFocus += (_, _) => { _focused = false; UpdateBorder(); };
        _passwordBox.GotFocus += (_, _) => { _focused = true; UpdateBorder(); };
        _passwordBox.LostFocus += (_, _) => { _focused = false; UpdateBorder(); };

        _textBox.KeyDown += (_, e) => OnKeyDown(e);
        _passwordBox.KeyDown += (_, e) => OnKeyDown(e);

        _inner.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(_icon, 0);
        Grid.SetColumn(_inputHost, 1);
        _inner.Children.Add(_icon);
        _inner.Children.Add(_inputHost);

        _inputHost.Children.Add(_placeholder);
        _inputHost.Children.Add(_textBox);
        _inputHost.Children.Add(_passwordBox);

        _box.Child = _inner;
        Content = _box;
    }

    public bool IsPasswordMode => _password;

    public string Placeholder
    {
        get => _placeholder.Text;
        set
        {
            _placeholder.Text = value;
            UpdatePlaceholder();
        }
    }

    public string Text
    {
        get => _password ? _passwordBox.Password : (_textBox.Text ?? "");
        set
        {
            if (_password)
            {
                _passwordBox.Password = value ?? "";
            }
            else
            {
                _textBox.Text = value ?? "";
                _textBox.SelectionStart = _textBox.Text.Length;
            }
            UpdatePlaceholder();
        }
    }

    public void SetPasswordMode(bool password)
    {
        _password = password;
        _textBox.Visibility = password ? Visibility.Collapsed : Visibility.Visible;
        _passwordBox.Visibility = password ? Visibility.Visible : Visibility.Collapsed;
        UpdatePlaceholder();
    }

    public void Apply(Palette p, double scale, bool rtl)
    {
        _p = p;
        Height = 56 * scale;
        _box.CornerRadius = new CornerRadius(18 * scale);
        _box.BorderThickness = new Thickness(1);
        _box.Padding = new Thickness(16 * scale, 0, 12 * scale, 0);
        _box.Background = Design.Solid(p.FieldBg);

        _inner.ColumnSpacing = 10 * scale;
        _icon.SetSize(20 * scale);
        _icon.SetBrush(Design.Solid(p.Muted));

        _textBox.FontSize = 16 * scale;
        _passwordBox.FontSize = 16 * scale;
        _textBox.Foreground = Design.Solid(p.Text);
        _passwordBox.Foreground = Design.Solid(p.Text);
        if (_center)
        {
            _textBox.TextAlignment = TextAlignment.Center;
            _textBox.CharacterSpacing = 375;
        }
        else
        {
            _textBox.TextAlignment = TextAlignment.Left;
            _textBox.CharacterSpacing = 0;
        }

        _placeholder.FontSize = 15 * scale;
        _placeholder.Foreground = Design.Solid(p.Muted);
        _placeholder.HorizontalAlignment = _center
            ? HorizontalAlignment.Center
            : (rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left);

        OverrideResources(_textBox, "TextControl", p);
        OverrideResources(_textBox, "PasswordBox", p);
        OverrideResources(_passwordBox, "PasswordBox", p);
        OverrideResources(_passwordBox, "TextControl", p);

        UpdateBorder();
    }

    private void OnKeyDown(KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;
        e.Handled = true;
        Submitted?.Invoke(this, EventArgs.Empty);
    }

    private void UpdatePlaceholder()
    {
        _placeholder.Visibility = string.IsNullOrEmpty(Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateBorder()
    {
        _box.BorderBrush = Design.Solid(_focused ? Design.Accent1 : _p.FieldBorder);
    }

    private static void OverrideResources(Control el, string prefix, Palette p)
    {
        var clear = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        foreach (var key in new[] { "Background", "BackgroundPointerOver", "BackgroundFocused", "BackgroundDisabled" })
            el.Resources[prefix + key] = clear;
        foreach (var key in new[] { "BorderBrush", "BorderBrushPointerOver", "BorderBrushFocused", "BorderBrushDisabled" })
            el.Resources[prefix + key] = clear;

        var fg = new SolidColorBrush(p.Text);
        el.Resources[prefix + "Foreground"] = fg;
        el.Resources[prefix + "ForegroundPointerOver"] = fg;
        el.Resources[prefix + "ForegroundFocused"] = fg;
        el.Resources[prefix + "ForegroundDisabled"] = new SolidColorBrush(Design.WithAlpha(p.Text, 0.5));

        var muted = new SolidColorBrush(p.Muted);
        el.Resources[prefix + "PlaceholderForeground"] = muted;
        el.Resources[prefix + "PlaceholderForegroundPointerOver"] = muted;
        el.Resources[prefix + "PlaceholderForegroundFocused"] = muted;
        el.Resources[prefix + "PlaceholderForegroundDisabled"] = muted;

        el.Resources[prefix + "BorderThemeThickness"] = new Thickness(0);
        el.Resources[prefix + "BorderThemeThicknessFocused"] = new Thickness(0);
        el.Resources[prefix + "ThemePadding"] = new Thickness(0);
    }
}

/// <summary>Primary button with the purple-blue gradient and a busy spinner.</summary>
public sealed class GradientButton : UserControl
{
    private readonly Border _root = new();
    private readonly StackPanel _content = new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly TextBlock _label = new()
    {
        Foreground = new SolidColorBrush(Design.White),
        FontWeight = FontWeights.SemiBold,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Icon _arrow = new(Design.Icons.ArrowRight);
    private readonly BusySpinner _spinner = new();
    private Palette _p = Design.Dark;
    private bool _busy;
    private bool _enabled = true;
    private bool _hover;
    private bool _pressed;

    public event EventHandler? Click;

    public GradientButton()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        IsTabStop = false;

        _arrow.SetBrush(Design.Solid(Design.White));
        _content.Children.Add(_label);
        _content.Children.Add(_arrow);

        var host = new Grid();
        host.Children.Add(_content);
        host.Children.Add(_spinner);
        _spinner.Visibility = Visibility.Collapsed;

        _root.Child = host;
        _root.Background = Design.HorizontalGradient(Design.Accent1, Design.Accent2);
        _root.Tapped += (_, _) =>
        {
            if (_busy || !_enabled) return;
            Click?.Invoke(this, EventArgs.Empty);
        };
        _root.PointerEntered += (_, _) => { _hover = true; UpdateOpacity(); };
        _root.PointerExited += (_, _) => { _hover = false; _pressed = false; UpdateOpacity(); };
        _root.PointerPressed += (_, _) => { _pressed = true; UpdateOpacity(); };
        _root.PointerReleased += (_, _) => { _pressed = false; UpdateOpacity(); };
        _root.PointerCanceled += (_, _) => { _pressed = false; UpdateOpacity(); };

        Content = _root;
    }

    public string Label
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    public bool ShowArrow
    {
        get => _arrow.Visibility == Visibility.Visible;
        set => _arrow.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    public bool IsBusy
    {
        get => _busy;
        set
        {
            _busy = value;
            _content.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            _spinner.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            _spinner.IsActive = value;
            UpdateOpacity();
        }
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            UpdateOpacity();
        }
    }

    public void Apply(Palette p, double scale, bool rtl)
    {
        _p = p;
        _root.Height = 56 * scale;
        _root.CornerRadius = new CornerRadius(20 * scale);
        _root.Background = Design.HorizontalGradient(p.AccentStart, p.AccentEnd);
        _label.FontSize = 16 * scale;
        _content.Spacing = 10 * scale;
        _arrow.SetSize(19 * scale);
        _arrow.RenderTransformOrigin = new Point(0.5, 0.5);
        _arrow.RenderTransform = new ScaleTransform { ScaleX = rtl ? -1 : 1 };
        _spinner.SetSize(22 * scale);
        _spinner.SetBrush(Design.Solid(Design.White));
    }

    private void UpdateOpacity()
    {
        if (!_enabled)
        {
            _root.Opacity = 0.6;
            return;
        }
        _root.Opacity = _pressed ? 0.85 : (_hover ? 0.93 : 1.0);
    }
}

/// <summary>Outlined button with a leading icon.</summary>
public sealed class OutlineButton : UserControl
{
    private readonly Border _root = new();
    private readonly StackPanel _content = new()
    {
        Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly Icon _icon;
    private readonly TextBlock _label = new()
    {
        FontWeight = FontWeights.Medium,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private bool _enabled = true;
    private bool _hover;
    private bool _pressed;

    public event EventHandler? Click;

    public OutlineButton(string iconData)
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        IsTabStop = false;
        _icon = new Icon(iconData);
        _content.Children.Add(_icon);
        _content.Children.Add(_label);
        _root.Child = _content;
        _root.BorderThickness = new Thickness(1);
        _root.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        _root.Tapped += (_, _) =>
        {
            if (!_enabled) return;
            Click?.Invoke(this, EventArgs.Empty);
        };
        _root.PointerEntered += (_, _) => { _hover = true; UpdateOpacity(); };
        _root.PointerExited += (_, _) => { _hover = false; _pressed = false; UpdateOpacity(); };
        _root.PointerPressed += (_, _) => { _pressed = true; UpdateOpacity(); };
        _root.PointerReleased += (_, _) => { _pressed = false; UpdateOpacity(); };
        _root.PointerCanceled += (_, _) => { _pressed = false; UpdateOpacity(); };
        Content = _root;
    }

    public string Label
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            UpdateOpacity();
        }
    }

    public void Apply(Palette p, double scale)
    {
        _root.Height = 56 * scale;
        _root.CornerRadius = new CornerRadius(20 * scale);
        _root.BorderBrush = Design.Solid(p.Outline);
        _content.Spacing = 9 * scale;
        _icon.SetSize(19 * scale);
        _icon.SetBrush(Design.Solid(p.Text));
        _label.FontSize = 16 * scale;
        _label.Foreground = Design.Solid(p.Text);
    }

    private void UpdateOpacity()
    {
        _root.Opacity = !_enabled ? 0.5 : (_pressed ? 0.75 : (_hover ? 0.88 : 1.0));
    }
}

/// <summary>Text-only action button.</summary>
public sealed class LinkButton : UserControl
{
    private readonly Border _root = new();
    private readonly TextBlock _label = new()
    {
        FontWeight = FontWeights.Medium,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private Palette _p = Design.Dark;
    private bool _enabled = true;

    public event EventHandler? Click;

    public LinkButton()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        IsTabStop = false;
        _root.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        _root.Child = _label;
        _root.Tapped += (_, _) =>
        {
            if (!_enabled) return;
            Click?.Invoke(this, EventArgs.Empty);
        };
        Content = _root;
    }

    public string Label
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            UpdateColor();
        }
    }

    public void Apply(Palette p, double scale)
    {
        _p = p;
        _root.CornerRadius = new CornerRadius(12 * scale);
        _root.Padding = new Thickness(14 * scale, 10 * scale, 14 * scale, 10 * scale);
        _label.FontSize = 14 * scale;
        UpdateColor();
    }

    private void UpdateColor()
    {
        _label.Foreground = Design.Solid(_enabled ? _p.Muted : Design.WithAlpha(_p.Muted, 0.5));
    }
}
