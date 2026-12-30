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
    }
}
