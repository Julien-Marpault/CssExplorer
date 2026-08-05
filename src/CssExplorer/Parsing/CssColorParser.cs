using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace CssExplorer.Parsing;

internal static class CssColorParser
{
    private static readonly Regex RgbPattern = new(
        @"^rgba?\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex HslPattern = new(
        @"^hsla?\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex HwbPattern = new(
        @"^hwb\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex LabPattern = new(
        @"^lab\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex LchPattern = new(
        @"^lch\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex OklabPattern = new(
        @"^oklab\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex OklchPattern = new(
        @"^oklch\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex ColorFnPattern = new(
        @"^color\(\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex ColorMixPattern = new(
        @"^color-mix\(\s*in\s+(\S+)\s*,\s*(.+)\s*\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static bool TryParse(string value, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        string trimmed = value.Trim();

        if (trimmed.StartsWith("#"))
            return TryParseHex(trimmed, out color);

        if (TryParseNamedColor(trimmed, out color))
            return true;

        Match match;

        match = RgbPattern.Match(trimmed);
        if (match.Success)
            return TryParseRgb(match.Groups[1].Value.Trim(), out color);

        match = HslPattern.Match(trimmed);
        if (match.Success)
            return TryParseHsl(match.Groups[1].Value.Trim(), out color);

        match = HwbPattern.Match(trimmed);
        if (match.Success)
            return TryParseHwb(match.Groups[1].Value.Trim(), out color);

        match = LabPattern.Match(trimmed);
        if (match.Success)
            return TryParseLab(match.Groups[1].Value.Trim(), out color);

        match = LchPattern.Match(trimmed);
        if (match.Success)
            return TryParseLch(match.Groups[1].Value.Trim(), out color);

        match = OklabPattern.Match(trimmed);
        if (match.Success)
            return TryParseOklab(match.Groups[1].Value.Trim(), out color);

        match = OklchPattern.Match(trimmed);
        if (match.Success)
            return TryParseOklch(match.Groups[1].Value.Trim(), out color);

        match = ColorFnPattern.Match(trimmed);
        if (match.Success)
            return TryParseColorFn(match.Groups[1].Value.Trim(), out color);

        match = ColorMixPattern.Match(trimmed);
        if (match.Success)
            return TryParseColorMix(match.Groups[2].Value.Trim(), out color);

        return false;
    }

    // --- Hex ---

    private static bool TryParseHex(string hex, out Color color)
    {
        color = default;
        string digits = hex.Substring(1);

        switch (digits.Length)
        {
            case 3:
                color = Color.FromRgb(
                    ParseHexPair(digits[0], digits[0]),
                    ParseHexPair(digits[1], digits[1]),
                    ParseHexPair(digits[2], digits[2]));
                return true;
            case 4:
                color = Color.FromArgb(
                    ParseHexPair(digits[3], digits[3]),
                    ParseHexPair(digits[0], digits[0]),
                    ParseHexPair(digits[1], digits[1]),
                    ParseHexPair(digits[2], digits[2]));
                return true;
            case 6:
                color = Color.FromRgb(
                    byte.Parse(digits.Substring(0, 2), NumberStyles.HexNumber),
                    byte.Parse(digits.Substring(2, 2), NumberStyles.HexNumber),
                    byte.Parse(digits.Substring(4, 2), NumberStyles.HexNumber));
                return true;
            case 8:
                color = Color.FromArgb(
                    byte.Parse(digits.Substring(6, 2), NumberStyles.HexNumber),
                    byte.Parse(digits.Substring(0, 2), NumberStyles.HexNumber),
                    byte.Parse(digits.Substring(2, 2), NumberStyles.HexNumber),
                    byte.Parse(digits.Substring(4, 2), NumberStyles.HexNumber));
                return true;
            default:
                return false;
        }
    }

    private static byte ParseHexPair(char c1, char c2)
    {
        return byte.Parse(new string([c1, c2]), NumberStyles.HexNumber);
    }

    // --- Named colors ---

    private static bool TryParseNamedColor(string name, out Color color)
    {
        color = default;
        if (NamedColors.TryGetValue(name.ToLowerInvariant(), out uint rgb))
        {
            if (name.ToLowerInvariant() == "transparent")
            {
                color = Color.FromArgb(0, 0, 0, 0);
            }
            else
            {
                color = Color.FromRgb(
                    (byte)((rgb >> 16) & 0xFF),
                    (byte)((rgb >> 8) & 0xFF),
                    (byte)(rgb & 0xFF));
            }
            return true;
        }
        return false;
    }

    // --- rgb() / rgba() ---

    private static bool TryParseRgb(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);

        if (tokens.Length == 4 && components.Contains(","))
        {
            color = Color.FromArgb(
                ToByte255(tokens[3].Value),
                tokens[0].ToByte(),
                tokens[1].ToByte(),
                tokens[2].ToByte());
            return true;
        }

        if (tokens.Length != 3)
            return false;

        color = Color.FromArgb(ToByte255(alpha), tokens[0].ToByte(), tokens[1].ToByte(), tokens[2].ToByte());
        return true;
    }

    // --- hsl() / hsla() ---

    private static bool TryParseHsl(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);

        if (tokens.Length == 4 && components.Contains(","))
        {
            double h = tokens[0].ToAngle();
            double s = tokens[1].Value / 100.0;
            double l = tokens[2].Value / 100.0;
            HslToRgb(h, s, l, out byte rr, out byte gg, out byte bb);
            color = Color.FromArgb(ToByte255(tokens[3].Value), rr, gg, bb);
            return true;
        }

        if (tokens.Length != 3)
            return false;

        double hue = tokens[0].ToAngle();
        double sat = tokens[1].Value / 100.0;
        double lit = tokens[2].Value / 100.0;

        HslToRgb(hue, sat, lit, out byte r, out byte g, out byte b);
        color = Color.FromArgb(ToByte255(alpha), r, g, b);
        return true;
    }

    // --- hwb() ---

    private static bool TryParseHwb(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);
        if (tokens.Length != 3)
            return false;

        double h = tokens[0].ToAngle();
        double w = tokens[1].Value / 100.0;
        double bk = tokens[2].Value / 100.0;

        double total = w + bk;
        if (total > 1.0)
        {
            w /= total;
            bk /= total;
        }

        HslToRgb(h, 1.0, 0.5, out byte rBase, out byte gBase, out byte bBase);
        byte r = ClampByte(rBase / 255.0 * (1 - w - bk) + w);
        byte g = ClampByte(gBase / 255.0 * (1 - w - bk) + w);
        byte b = ClampByte(bBase / 255.0 * (1 - w - bk) + w);

        color = Color.FromArgb(ToByte255(alpha), r, g, b);
        return true;
    }

    // --- lab() ---

    private static bool TryParseLab(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);
        if (tokens.Length != 3)
            return false;

        double L = tokens[0].ToScaled(100.0);
        double a = tokens[1].Value;
        double b = tokens[2].Value;

        LabToXyz(L, a, b, out double x, out double y, out double z);
        XyzToSrgb(x, y, z, out byte rr, out byte gg, out byte bb);
        color = Color.FromArgb(ToByte255(alpha), rr, gg, bb);
        return true;
    }

    // --- lch() ---

    private static bool TryParseLch(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);
        if (tokens.Length != 3)
            return false;

        double L = tokens[0].ToScaled(100.0);
        double C = tokens[1].Value;
        double H = tokens[2].ToAngle();

        double hRad = H * Math.PI / 180.0;
        double a = C * Math.Cos(hRad);
        double b = C * Math.Sin(hRad);

        LabToXyz(L, a, b, out double x, out double y, out double z);
        XyzToSrgb(x, y, z, out byte rr, out byte gg, out byte bb);
        color = Color.FromArgb(ToByte255(alpha), rr, gg, bb);
        return true;
    }

    // --- oklab() ---

    private static bool TryParseOklab(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);
        if (tokens.Length != 3)
            return false;

        double L = tokens[0].ToScaled(1.0);
        double a = tokens[1].Value;
        double b = tokens[2].Value;

        OklabToSrgb(L, a, b, out byte rr, out byte gg, out byte bb);
        color = Color.FromArgb(ToByte255(alpha), rr, gg, bb);
        return true;
    }

    // --- oklch() ---

    private static bool TryParseOklch(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        CssNumericToken[] tokens = CssNumericToken.ParseAll(components);
        if (tokens.Length != 3)
            return false;

        double L = tokens[0].ToScaled(1.0);
        double C = tokens[1].ToScaled(0.4);
        double H = tokens[2].ToAngle();

        double hRad = H * Math.PI / 180.0;
        double a = C * Math.Cos(hRad);
        double b = C * Math.Sin(hRad);

        OklabToSrgb(L, a, b, out byte rr, out byte gg, out byte bb);
        color = Color.FromArgb(ToByte255(alpha), rr, gg, bb);
        return true;
    }

    // --- color() ---

    private static bool TryParseColorFn(string inner, out Color color)
    {
        color = default;
        SplitAlpha(inner, out string components, out double alpha);
        string[] rawTokens = components.Split([' '], StringSplitOptions.RemoveEmptyEntries);
        if (rawTokens.Length < 4)
            return false;

        string space = rawTokens[0].ToLowerInvariant();
        CssNumericToken r = CssNumericToken.Parse(rawTokens[1]);
        CssNumericToken g = CssNumericToken.Parse(rawTokens[2]);
        CssNumericToken b = CssNumericToken.Parse(rawTokens[3]);

        switch (space)
        {
            case "srgb":
                color = Color.FromArgb(ToByte255(alpha), r.ToByteScaled(), g.ToByteScaled(), b.ToByteScaled());
                return true;
            case "display-p3":
                DisplayP3ToSrgb(r.Value, g.Value, b.Value, out byte rr, out byte gg, out byte bb);
                color = Color.FromArgb(ToByte255(alpha), rr, gg, bb);
                return true;
            default:
                return false;
        }
    }

    // --- color-mix() ---

    private static bool TryParseColorMix(string colorsStr, out Color color)
    {
        color = default;

        string[] parts = SplitColorMixColors(colorsStr);
        if (parts.Length != 2)
            return false;

        ParseColorWithPercent(parts[0].Trim(), out string color1Str, out double? pct1);
        ParseColorWithPercent(parts[1].Trim(), out string color2Str, out double? pct2);

        if (!TryParse(color1Str, out Color c1) || !TryParse(color2Str, out Color c2))
            return false;

        double p1 = pct1 ?? 50;
        double p2 = pct2 ?? 50;
        double total = p1 + p2;
        if (total > 0)
        {
            p1 /= total;
            p2 /= total;
        }

        byte r = ClampByte(c1.R / 255.0 * p1 + c2.R / 255.0 * p2);
        byte g = ClampByte(c1.G / 255.0 * p1 + c2.G / 255.0 * p2);
        byte b = ClampByte(c1.B / 255.0 * p1 + c2.B / 255.0 * p2);
        byte a = (byte)Math.Round(c1.A * p1 + c2.A * p2);

        color = Color.FromArgb(a, r, g, b);
        return true;
    }

    private static string[] SplitColorMixColors(string colorsStr)
    {
        int depth = 0;
        for (int i = 0; i < colorsStr.Length; i++)
        {
            char c = colorsStr[i];
            if (c == '(') depth++;
            else if (c == ')') depth--;
            else if (c == ',' && depth == 0)
            {
                return [colorsStr.Substring(0, i), colorsStr.Substring(i + 1)];
            }
        }
        return [];
    }

    private static void ParseColorWithPercent(string input, out string colorStr, out double? percent)
    {
        percent = null;
        Match m = Regex.Match(input.Trim(), @"^(.+?)\s+(\d+(?:\.\d+)?)%$");
        if (m.Success)
        {
            colorStr = m.Groups[1].Value.Trim();
            percent = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        }
        else
        {
            colorStr = input.Trim();
        }
    }

    // --- Color space conversions ---

    private static void HslToRgb(double h, double s, double l, out byte r, out byte g, out byte b)
    {
        h = ((h % 360) + 360) % 360;
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h / 60.0 % 2 - 1));
        double m = l - c / 2;

        double r1, g1, b1;
        if (h < 60) { r1 = c; g1 = x; b1 = 0; }
        else if (h < 120) { r1 = x; g1 = c; b1 = 0; }
        else if (h < 180) { r1 = 0; g1 = c; b1 = x; }
        else if (h < 240) { r1 = 0; g1 = x; b1 = c; }
        else if (h < 300) { r1 = x; g1 = 0; b1 = c; }
        else { r1 = c; g1 = 0; b1 = x; }

        r = ClampByte(r1 + m);
        g = ClampByte(g1 + m);
        b = ClampByte(b1 + m);
    }

    private static void LabToXyz(double L, double a, double b, out double x, out double y, out double z)
    {
        double fy = (L + 16.0) / 116.0;
        double fx = a / 500.0 + fy;
        double fz = fy - b / 200.0;

        double epsilon = 216.0 / 24389.0;
        double kappa = 24389.0 / 27.0;

        double xr = fx * fx * fx > epsilon ? fx * fx * fx : (116.0 * fx - 16.0) / kappa;
        double yr = L > kappa * epsilon ? Math.Pow((L + 16.0) / 116.0, 3) : L / kappa;
        double zr = fz * fz * fz > epsilon ? fz * fz * fz : (116.0 * fz - 16.0) / kappa;

        x = xr * 0.95047;
        y = yr * 1.00000;
        z = zr * 1.08883;
    }

    private static void XyzToSrgb(double x, double y, double z, out byte r, out byte g, out byte b)
    {
        double rl = 3.2404542 * x - 1.5371385 * y - 0.4985314 * z;
        double gl = -0.9692660 * x + 1.8760108 * y + 0.0415560 * z;
        double bl = 0.0556434 * x - 0.2040259 * y + 1.0572252 * z;

        r = ClampByte(LinearToSrgb(rl));
        g = ClampByte(LinearToSrgb(gl));
        b = ClampByte(LinearToSrgb(bl));
    }

    private static void OklabToSrgb(double L, double a, double b, out byte rr, out byte gg, out byte bb)
    {
        double l_ = L + 0.3963377774 * a + 0.2158037573 * b;
        double m_ = L - 0.1055613458 * a - 0.0638541728 * b;
        double s_ = L - 0.0894841775 * a - 1.2914855480 * b;

        double l = l_ * l_ * l_;
        double m = m_ * m_ * m_;
        double s = s_ * s_ * s_;

        double rl = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        double gl = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        double bl = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;

        rr = ClampByte(LinearToSrgb(rl));
        gg = ClampByte(LinearToSrgb(gl));
        bb = ClampByte(LinearToSrgb(bl));
    }

    private static void DisplayP3ToSrgb(double r, double g, double b, out byte rr, out byte gg, out byte bb)
    {
        double rl = SrgbToLinear(r);
        double gl = SrgbToLinear(g);
        double bl = SrgbToLinear(b);

        double x = 0.4865709 * rl + 0.2656677 * gl + 0.1982173 * bl;
        double y = 0.2289746 * rl + 0.6917385 * gl + 0.0792869 * bl;
        double z = 0.0000000 * rl + 0.0451134 * gl + 1.0439444 * bl;

        XyzToSrgb(x, y, z, out rr, out gg, out bb);
    }

    private static double LinearToSrgb(double c)
    {
        if (c <= 0.0031308)
            return 12.92 * c;
        return 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
    }

    private static double SrgbToLinear(double c)
    {
        if (c <= 0.04045)
            return c / 12.92;
        return Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static void SplitAlpha(string inner, out string components, out double alpha)
    {
        alpha = 1.0;
        int slashIdx = inner.LastIndexOf('/');
        if (slashIdx >= 0)
        {
            string alphaStr = inner.Substring(slashIdx + 1).Trim().TrimEnd('%');
            bool isPercent = inner.Substring(slashIdx + 1).Trim().EndsWith("%");
            if (double.TryParse(alphaStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double a))
                alpha = isPercent ? a / 100.0 : a;
            components = inner.Substring(0, slashIdx).Trim();
        }
        else
        {
            components = inner;
        }
    }

    private static byte ToByte255(double val)
    {
        return (byte)Math.Max(0, Math.Min(255, Math.Round(val * 255)));
    }

    private static byte ClampByte(double val)
    {
        return (byte)Math.Max(0, Math.Min(255, Math.Round(val * 255)));
    }

    // --- Named colors (CSS Level 4) ---

    private static readonly Dictionary<string, uint> NamedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["transparent"] = 0x000000,
        ["aliceblue"] = 0xF0F8FF, ["antiquewhite"] = 0xFAEBD7, ["aqua"] = 0x00FFFF,
        ["aquamarine"] = 0x7FFFD4, ["azure"] = 0xF0FFFF, ["beige"] = 0xF5F5DC,
        ["bisque"] = 0xFFE4C4, ["black"] = 0x000000, ["blanchedalmond"] = 0xFFEBCD,
        ["blue"] = 0x0000FF, ["blueviolet"] = 0x8A2BE2, ["brown"] = 0xA52A2A,
        ["burlywood"] = 0xDEB887, ["cadetblue"] = 0x5F9EA0, ["chartreuse"] = 0x7FFF00,
        ["chocolate"] = 0xD2691E, ["coral"] = 0xFF7F50, ["cornflowerblue"] = 0x6495ED,
        ["cornsilk"] = 0xFFF8DC, ["crimson"] = 0xDC143C, ["cyan"] = 0x00FFFF,
        ["darkblue"] = 0x00008B, ["darkcyan"] = 0x008B8B, ["darkgoldenrod"] = 0xB8860B,
        ["darkgray"] = 0xA9A9A9, ["darkgreen"] = 0x006400, ["darkgrey"] = 0xA9A9A9,
        ["darkkhaki"] = 0xBDB76B, ["darkmagenta"] = 0x8B008B, ["darkolivegreen"] = 0x556B2F,
        ["darkorange"] = 0xFF8C00, ["darkorchid"] = 0x9932CC, ["darkred"] = 0x8B0000,
        ["darksalmon"] = 0xE9967A, ["darkseagreen"] = 0x8FBC8F, ["darkslateblue"] = 0x483D8B,
        ["darkslategray"] = 0x2F4F4F, ["darkslategrey"] = 0x2F4F4F, ["darkturquoise"] = 0x00CED1,
        ["darkviolet"] = 0x9400D3, ["deeppink"] = 0xFF1493, ["deepskyblue"] = 0x00BFFF,
        ["dimgray"] = 0x696969, ["dimgrey"] = 0x696969, ["dodgerblue"] = 0x1E90FF,
        ["firebrick"] = 0xB22222, ["floralwhite"] = 0xFFFAF0, ["forestgreen"] = 0x228B22,
        ["fuchsia"] = 0xFF00FF, ["gainsboro"] = 0xDCDCDC, ["ghostwhite"] = 0xF8F8FF,
        ["gold"] = 0xFFD700, ["goldenrod"] = 0xDAA520, ["gray"] = 0x808080,
        ["green"] = 0x008000, ["greenyellow"] = 0xADFF2F, ["grey"] = 0x808080,
        ["honeydew"] = 0xF0FFF0, ["hotpink"] = 0xFF69B4, ["indianred"] = 0xCD5C5C,
        ["indigo"] = 0x4B0082, ["ivory"] = 0xFFFFF0, ["khaki"] = 0xF0E68C,
        ["lavender"] = 0xE6E6FA, ["lavenderblush"] = 0xFFF0F5, ["lawngreen"] = 0x7CFC00,
        ["lemonchiffon"] = 0xFFFACD, ["lightblue"] = 0xADD8E6, ["lightcoral"] = 0xF08080,
        ["lightcyan"] = 0xE0FFFF, ["lightgoldenrodyellow"] = 0xFAFAD2, ["lightgray"] = 0xD3D3D3,
        ["lightgreen"] = 0x90EE90, ["lightgrey"] = 0xD3D3D3, ["lightpink"] = 0xFFB6C1,
        ["lightsalmon"] = 0xFFA07A, ["lightseagreen"] = 0x20B2AA, ["lightskyblue"] = 0x87CEFA,
        ["lightslategray"] = 0x778899, ["lightslategrey"] = 0x778899, ["lightsteelblue"] = 0xB0C4DE,
        ["lightyellow"] = 0xFFFFE0, ["lime"] = 0x00FF00, ["limegreen"] = 0x32CD32,
        ["linen"] = 0xFAF0E6, ["magenta"] = 0xFF00FF, ["maroon"] = 0x800000,
        ["mediumaquamarine"] = 0x66CDAA, ["mediumblue"] = 0x0000CD, ["mediumorchid"] = 0xBA55D3,
        ["mediumpurple"] = 0x9370DB, ["mediumseagreen"] = 0x3CB371, ["mediumslateblue"] = 0x7B68EE,
        ["mediumspringgreen"] = 0x00FA9A, ["mediumturquoise"] = 0x48D1CC, ["mediumvioletred"] = 0xC71585,
        ["midnightblue"] = 0x191970, ["mintcream"] = 0xF5FFFA, ["mistyrose"] = 0xFFE4E1,
        ["moccasin"] = 0xFFE4B5, ["navajowhite"] = 0xFFDEAD, ["navy"] = 0x000080,
        ["oldlace"] = 0xFDF5E6, ["olive"] = 0x808000, ["olivedrab"] = 0x6B8E23,
        ["orange"] = 0xFFA500, ["orangered"] = 0xFF4500, ["orchid"] = 0xDA70D6,
        ["palegoldenrod"] = 0xEEE8AA, ["palegreen"] = 0x98FB98, ["paleturquoise"] = 0xAFEEEE,
        ["palevioletred"] = 0xDB7093, ["papayawhip"] = 0xFFEFD5, ["peachpuff"] = 0xFFDAB9,
        ["peru"] = 0xCD853F, ["pink"] = 0xFFC0CB, ["plum"] = 0xDDA0DD,
        ["powderblue"] = 0xB0E0E6, ["purple"] = 0x800080, ["rebeccapurple"] = 0x663399,
        ["red"] = 0xFF0000, ["rosybrown"] = 0xBC8F8F, ["royalblue"] = 0x4169E1,
        ["saddlebrown"] = 0x8B4513, ["salmon"] = 0xFA8072, ["sandybrown"] = 0xF4A460,
        ["seagreen"] = 0x2E8B57, ["seashell"] = 0xFFF5EE, ["sienna"] = 0xA0522D,
        ["silver"] = 0xC0C0C0, ["skyblue"] = 0x87CEEB, ["slateblue"] = 0x6A5ACD,
        ["slategray"] = 0x708090, ["slategrey"] = 0x708090, ["snow"] = 0xFFFAFA,
        ["springgreen"] = 0x00FF7F, ["steelblue"] = 0x4682B4, ["tan"] = 0xD2B48C,
        ["teal"] = 0x008080, ["thistle"] = 0xD8BFD8, ["tomato"] = 0xFF6347,
        ["turquoise"] = 0x40E0D0, ["violet"] = 0xEE82EE, ["wheat"] = 0xF5DEB3,
        ["white"] = 0xFFFFFF, ["whitesmoke"] = 0xF5F5F5, ["yellow"] = 0xFFFF00,
        ["yellowgreen"] = 0x9ACD32
    };
}
