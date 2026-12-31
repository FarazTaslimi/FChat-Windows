using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using FontWeight = Windows.UI.Text.FontWeight;

namespace FChat.Windows;

/// <summary>Colors of the login screen. The Android app uses the same values.</summary>
public sealed class Palette
{
    public Color BgTop { get; init; }
    public Color BgBottom { get; init; }
    public Color BlobA { get; init; }
    public Color BlobB { get; init; }
    public Color Text { get; init; }
    public Color Muted { get; init; }
    public Color FieldBg { get; init; }
    public Color FieldBorder { get; init; }
    public Color AccentStart { get; init; }
    public Color AccentEnd { get; init; }
    public Color Outline { get; init; }
    public Color Error { get; init; }
}

/// <summary>Shared design tokens, palettes, fonts and icon paths.</summary>
public static class Design
{
    public static readonly Color Accent1 = C(0xFF8B5CF6);
    public static readonly Color Accent2 = C(0xFF3B82F6);
    public static readonly Color White = C(0xFFFFFFFF);

    public static readonly Palette Dark = new()
    {
        BgTop = C(0xFF0D0926),
        BgBottom = C(0xFF070512),
        BlobA = C(0x995B3FD6),
        BlobB = C(0x802A4BD7),
        Text = C(0xFFFFFFFF),
        Muted = C(0xFFA9A6C4),
        FieldBg = C(0xCC161331),
        FieldBorder = C(0xFF35315E),
        AccentStart = C(0xFF8B5CF6),
        AccentEnd = C(0xFF3B82F6),
        Outline = C(0xFF4B4775),
        Error = C(0xFFFF7A90),
    };

    public static readonly Palette Light = new()
    {
        BgTop = C(0xFFF7F5FF),
        BgBottom = C(0xFFEAE7FB),
        BlobA = C(0x99B39DFF),
        BlobB = C(0x80A5C2FF),
        Text = C(0xFF17132B),
        Muted = C(0xFF625E7E),
        FieldBg = C(0xE6FFFFFF),
        FieldBorder = C(0xFFD6D0EF),
        AccentStart = C(0xFF8B5CF6),
        AccentEnd = C(0xFF3B82F6),
        Outline = C(0xFFB9B2DB),
        Error = C(0xFFC0324A),
    };

    public static Color C(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    public static Color WithAlpha(Color color, double alpha) =>
        Color.FromArgb((byte)Math.Clamp(Math.Round(alpha * 255), 0, 255), color.R, color.G, color.B);

    public static SolidColorBrush Solid(Color color) => new(color);

    public static FontFamily Font(string lang, string weight) => new(lang == "fa"
        ? $"ms-appx:///Assets/Fonts/vazirmatn_{weight}.ttf#Vazirmatn"
        : $"ms-appx:///Assets/Fonts/inter_{weight}.ttf#Inter");

    public static string WeightKey(FontWeight weight)
    {
        if (weight.Weight == FontWeights.ExtraBold.Weight) return "extrabold";
        if (weight.Weight == FontWeights.Bold.Weight) return "bold";
        if (weight.Weight == FontWeights.SemiBold.Weight) return "semibold";
        if (weight.Weight == FontWeights.Medium.Weight) return "medium";
        return "regular";
    }

    public static LinearGradientBrush HorizontalGradient(Color start, Color end)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = new global::Windows.Foundation.Point(1, 0),
        };
        brush.GradientStops.Add(new GradientStop { Color = start, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = end, Offset = 1 });
        return brush;
    }

    public static LinearGradientBrush DiagonalGradient(Color start, Color end)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = new global::Windows.Foundation.Point(1, 1),
        };
        brush.GradientStops.Add(new GradientStop { Color = start, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = end, Offset = 1 });
        return brush;
    }

    public static RadialGradientBrush Radial(Color color)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop { Color = color, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = Color.FromArgb(0, color.R, color.G, color.B), Offset = 1 });
        return brush;
    }

    /// <summary>Lucide icon paths. The Android drawables use the same paths.</summary>
    public static class Icons
    {
        public const string Mail = "M4,4 H20 A2,2 0 0 1 22,6 V18 A2,2 0 0 1 20,20 H4 A2,2 0 0 1 2,18 V6 A2,2 0 0 1 4,4 Z M22,7 L13.03,12.7 A1.94,1.94 0 0 1 10.97,12.7 L2,7";
        public const string Lock = "M5,11 H19 A2,2 0 0 1 21,13 V20 A2,2 0 0 1 19,22 H5 A2,2 0 0 1 3,20 V13 A2,2 0 0 1 5,11 Z M7 11V7a5 5 0 0 1 10 0v4";
        public const string User = "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2 M12,3 A4,4 0 1 1 12,11 A4,4 0 1 1 12,3 Z";
        public const string Check = "M20 6 9 17l-5-5";
        public const string ArrowRight = "M5 12h14 M12 5l7 7-7 7";
        public const string Heart = "M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7Z";
        public const string Moon = "M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z";
        public const string Sun = "M12,8 A4,4 0 1 1 12,16 A4,4 0 1 1 12,8 Z M12 2v2 M12 20v2 M4.93 4.93l1.41 1.41 M17.66 17.66l1.41 1.41 M2 12h2 M20 12h2 M6.34 17.66l-1.41 1.41 M19.07 4.93l-1.41 1.41";
        public const string Logo = "M 8.6,51.2 C 22.36,51.2 20.64,11.52 34.4,11.52 C 46.44,11.52 41.28,46.08 53.32,46.08 C 65.36,46.08 63.64,12.8 77.4,11.52";
        public const string Archive = "M3 4h18v4H3V4Z M5 8v11a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V8 M10 12h4";
        public const string Bell = "M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9 M10.3 21a1.94 1.94 0 0 0 3.4 0";
        public const string BellOff = "M9.2 21a1.94 1.94 0 0 0 3.4 0 M6 8a6 6 0 0 1 9.6-4.8 M18 8c0 7 3 9 3 9H8 M3 3l18 18";
        public const string Call = "M21.5 16.6v2.7a2 2 0 0 1-2.2 2 19.6 19.6 0 0 1-8.5-3 19.3 19.3 0 0 1-6-6 19.6 19.6 0 0 1-3-8.5 2 2 0 0 1 2-2.2h2.7a2 2 0 0 1 2 1.7c.1.9.4 1.9.7 2.8a2 2 0 0 1-.5 2.1L7.6 9.3a16 16 0 0 0 6 6l1.1-1.1a2 2 0 0 1 2.1-.5c.9.3 1.9.6 2.8.7a2 2 0 0 1 1.9 2.2Z";
        public const string CaretDown = "M6 9 L12 15 L18 9";
        public const string ChatBubble = "M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5Z";
        public const string ChatFill = "M12 2.7C6.5 2.7 2.2 6.4 2.2 11c0 2.4 1 4.5 2.9 6-.2 1.4-1 2.7-2.1 3.6 2.2.1 4.2-.5 5.7-1.5 1.1.3 2.2.4 3.3.4 5.5 0 9.8-3.7 9.8-8.5S17.5 2.7 12 2.7Z";
        public const string CheckDouble = "M1.4 8.8 L5 12.4 L12.4 4.5 M9.2 11.7 L11 13.5 L20.4 3.4";
        public const string ChevronLeft = "M15 6l-6 6 6 6";
        public const string Close = "M6 6 L18 18 M18 6 L6 18";
        public const string Compass = "M21.2 12 A9.2 9.2 0 1 1 2.8 12 A9.2 9.2 0 1 1 21.2 12 Z M15.8 8.2 L13.7 13.7 L8.2 15.8 L10.3 10.3 Z";
        public const string Dots = "M13.75 5 A1.75 1.75 0 1 1 10.25 5 A1.75 1.75 0 1 1 13.75 5 Z M13.75 12 A1.75 1.75 0 1 1 10.25 12 A1.75 1.75 0 1 1 13.75 12 Z M13.75 19 A1.75 1.75 0 1 1 10.25 19 A1.75 1.75 0 1 1 13.75 19 Z";
        public const string Edit = "M12 20h9 M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5Z";
        public const string FilterGrid = "M3 5a2 2 0 0 1 2-2h2.5a2 2 0 0 1 2 2v2.5a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5Z M13 5a2 2 0 0 1 2-2h2.5a2 2 0 0 1 2 2v2.5a2 2 0 0 1-2 2H15a2 2 0 0 1-2-2V5Z M3 15a2 2 0 0 1 2-2h2.5a2 2 0 0 1 2 2v2.5a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V15Z M13 15a2 2 0 0 1 2-2h2.5a2 2 0 0 1 2 2v2.5a2 2 0 0 1-2 2H15a2 2 0 0 1-2-2V15Z";
        public const string Folder = "M3 7a2 2 0 0 1 2-2h4l2 2.5h8a2 2 0 0 1 2 2V18a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7Z";
        public const string FolderChannel = "m3 11 18-5v12L3 14v-3Z M11.6 16.8a3 3 0 1 1-5.8-1.6";
        public const string FolderGroup = "M12.4 8.5 A3.4 3.4 0 1 1 5.6 8.5 A3.4 3.4 0 1 1 12.4 8.5 Z M2.8 19.6c.4-3.1 2.8-5 6.2-5s5.8 1.9 6.2 5 M15.8 5.6a3 3 0 0 1 0 5.8 M17.5 14.8c2 .5 3.4 2.2 3.7 4.8";
        public const string FolderPlus = "M3 7a2 2 0 0 1 2-2h4l2 2.5h8a2 2 0 0 1 2 2V18a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7Z M12 11v6 M9 14h6";
        public const string FolderUnread = "M5.6 4.8h12.8a3.2 3.2 0 0 1 3.2 3.2v8a3.2 3.2 0 0 1-3.2 3.2H5.6A3.2 3.2 0 0 1 2.4 16V8a3.2 3.2 0 0 1 3.2-3.2Z M2.6 7.4 12 13l9.4-5.6";
        public const string FolderUser = "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2 M16 7 A4 4 0 1 1 8 7 A4 4 0 1 1 16 7 Z";
        public const string Gamepad = "M17.32 5H6.68a4 4 0 0 0-3.978 3.59c-.006.052-.01.101-.017.152C2.604 9.416 2 14.456 2 16a3 3 0 0 0 3 3c1 0 1.5-.5 2-1l1.414-1.414A2 2 0 0 1 9.828 16h4.344a2 2 0 0 1 1.414.586L17 18c.5.5 1 1 2 1a3 3 0 0 0 3-3c0-1.545-.604-6.584-.685-7.258-.007-.05-.011-.1-.017-.151A4 4 0 0 0 17.32 5Z M6 12h4m-2-2v4 M15 13h.01M18 11h.01";
        public const string HeartFill = "M12 20.4 4.9 13.3a5 5 0 0 1 7.1-7.1 5 5 0 0 1 7.1 7.1L12 20.4Z";
        public const string Logout = "M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4 M16 17l5-5-5-5 M21 12H9";
        public const string Mic = "M15 5v5a3 3 0 1 1-6 0V5a3 3 0 1 1 6 0Z M5.5 11a6.5 6.5 0 0 0 13 0 M12 17.5V21 M8.5 21h7";
        public const string Music = "M9 18V5l12-2v13 M12 18 A3 3 0 1 1 6 18 A3 3 0 1 1 12 18 Z M21 16 A3 3 0 1 1 15 16 A3 3 0 1 1 21 16 Z";
        public const string Pin = "M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7a1 1 0 0 1 1-1 2 2 0 0 0 0-4H8a2 2 0 0 0 0 4 1 1 0 0 1 1 1v3.76Z M12 17v5";
        public const string Play = "M8 5.14v13.72a1 1 0 0 0 1.52.85l11-6.86a1 1 0 0 0 0-1.7l-11-6.86A1 1 0 0 0 8 5.14Z";
        public const string Plus = "M12 5 V19 M5 12 H19";
        public const string Refresh = "M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8 M21 3v5h-5 M21 12a9 9 0 0 1-9 9 9.75 9.75 0 0 1-6.74-2.74L3 16 M8 16H3v5";
        public const string Search = "M17.9 10.8 A7.1 7.1 0 1 1 3.7 10.8 A7.1 7.1 0 1 1 17.9 10.8 Z M16.3 16.3 L20.2 20.2";
        public const string Send = "M22 2 11 13 M22 2l-7 20-4-9-9-4 20-7Z";
        public const string Settings = "M4 6h9 M17 6h3 M4 12h3 M11 12h9 M4 18h9 M17 18h3 M17 6 A2 2 0 1 1 13 6 A2 2 0 1 1 17 6 Z M11 12 A2 2 0 1 1 7 12 A2 2 0 1 1 11 12 Z M17 18 A2 2 0 1 1 13 18 A2 2 0 1 1 17 18 Z";
        public const string Star = "M12 3.2l2.6 5.3 5.9.9-4.3 4.1 1 5.8L12 16.6l-5.2 2.7 1-5.8-4.3-4.1 5.9-.9L12 3.2Z";
        public const string Trash = "M3 6h18 M8 6V4a1 1 0 0 1 1-1h6a1 1 0 0 1 1 1v2 M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6 M10 11v6 M14 11v6";
        public const string Work = "M4 8a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V8Z M9 6V5a2 2 0 0 1 2-2h2a2 2 0 0 1 2 2v1 M4 12h16";
        public const string Smile = "M21.2 12 A9.2 9.2 0 1 1 2.8 12 A9.2 9.2 0 1 1 21.2 12 Z M8.5 14.5c1 1.5 2.2 2.2 3.5 2.2s2.5-.7 3.5-2.2 M9 9h.01 M15 9h.01";
        public const string Paperclip = "M21.44 11.05l-9.19 9.19a6 6 0 0 1-8.49-8.49l9.19-9.19a4 4 0 0 1 5.66 5.66l-9.2 9.19a2 2 0 0 1-2.83-2.83l8.49-8.48";
        public const string Video = "M22 8l-6 4 6 4V8Z M14 6H4a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2Z";
        public const string External = "M15 3h6v6 M10 14 21 3 M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6";
        public const string Reply = "M9 17 4 12l5-5 M20 18v-2a4 4 0 0 0-4-4H4";
        public const string Copy = "M9 9h11a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H9a2 2 0 0 1-2-2v-9a2 2 0 0 1 2-2Z M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1";
        public const string Document = "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8Z M14 2v6h6 M8 13h8 M8 17h5";
    }
}

/// <summary>Colors of the chats page. The Android app uses the same values.</summary>
public static class ChatColors
{
    public static readonly Color Text = Design.C(0xFFF5F3FF);
    public static readonly Color Preview = Design.C(0xFFB3B1D2);
    public static readonly Color Time = Design.C(0xFFCBC9E4);
    public static readonly Color Faint = Design.C(0xFF9293B5);
    public static readonly Color Accent = Design.C(0xFF9B7BFF);
    public static readonly Color Danger = Design.C(0xFFFF7A90);
    public static readonly Color NavText = Design.C(0xFF9394B6);
    public static readonly Color Green = Design.C(0xFF2FE36C);
    public static readonly Color Transparent = Color.FromArgb(0, 0, 0, 0);

    public static LinearGradientBrush Linear(Color a, Color b, bool vertical = false)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = vertical ? new global::Windows.Foundation.Point(0, 1) : new global::Windows.Foundation.Point(1, 1),
        };
        brush.GradientStops.Add(new GradientStop { Color = a, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = b, Offset = 1 });
        return brush;
    }

    public static LinearGradientBrush Linear3(Color a, Color b, Color c)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = new global::Windows.Foundation.Point(1, 1),
        };
        brush.GradientStops.Add(new GradientStop { Color = a, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = b, Offset = 0.5 });
        brush.GradientStops.Add(new GradientStop { Color = c, Offset = 1 });
        return brush;
    }

    public static LinearGradientBrush Vertical(Color a, Color b)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new global::Windows.Foundation.Point(0, 0),
            EndPoint = new global::Windows.Foundation.Point(0, 1),
        };
        brush.GradientStops.Add(new GradientStop { Color = a, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = b, Offset = 1 });
        return brush;
    }

    public static RadialGradientBrush Radial(Color inner, Color outer)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop { Color = inner, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = outer, Offset = 1 });
        return brush;
    }
}
