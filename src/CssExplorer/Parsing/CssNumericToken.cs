using System;
using System.Globalization;

namespace CssExplorer.Parsing;

internal enum CssUnit : byte
{
    None,
    Percent,
    Deg,
    Rad,
    Turn,
    Grad
}

internal readonly struct CssNumericToken : IEquatable<CssNumericToken>
{
    public double Value { get; }
    public CssUnit Unit { get; }
    public bool IsPercent => Unit == CssUnit.Percent;

    private CssNumericToken(double value, CssUnit unit)
    {
        Value = value;
        Unit = unit;
    }

    public static CssNumericToken Parse(string raw)
    {
        (CssUnit unit, string stripped) = StripUnit(raw.Trim());
        double.TryParse(stripped, NumberStyles.Float, CultureInfo.InvariantCulture, out double value);
        return new CssNumericToken(value, unit);
    }

    public static CssNumericToken[] ParseAll(string components)
    {
        string[] rawTokens = components
            .Replace(",", " ")
            .Split([' '], StringSplitOptions.RemoveEmptyEntries);

        CssNumericToken[] result = new CssNumericToken[rawTokens.Length];
        for (int i = 0; i < rawTokens.Length; i++)
        {
            (CssUnit unit, string stripped) = StripUnit(rawTokens[i].Trim());
            if (!double.TryParse(stripped, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                return [];
            result[i] = new CssNumericToken(value, unit);
        }
        return result;
    }

    public byte ToByte()
    {
        double v = IsPercent ? Value / 100.0 * 255.0 : Value;
        return (byte)Math.Max(0, Math.Min(255, Math.Round(v)));
    }

    public double ToAngle() => Unit switch
    {
        CssUnit.Rad => Value * 180.0 / Math.PI,
        CssUnit.Turn => Value * 360.0,
        CssUnit.Grad => Value * 0.9,
        _ => Value
    };

    public double ToScaled(double maxValue) => IsPercent ? Value / 100.0 * maxValue : Value;

    public byte ToByteScaled()
    {
        return (byte)Math.Max(0, Math.Min(255, Math.Round(Value * 255)));
    }

    public bool Equals(CssNumericToken other) => Value.Equals(other.Value) && Unit == other.Unit;
    public override bool Equals(object obj) => obj is CssNumericToken other && Equals(other);
    public override int GetHashCode() => (Value.GetHashCode() * 397) ^ Unit.GetHashCode();
    public static bool operator ==(CssNumericToken left, CssNumericToken right) => left.Equals(right);
    public static bool operator !=(CssNumericToken left, CssNumericToken right) => !left.Equals(right);

    private static (CssUnit Unit, string Stripped) StripUnit(string token)
    {
        if (token.EndsWith("%")) return (CssUnit.Percent, token.Substring(0, token.Length - 1));
        if (token.EndsWith("grad")) return (CssUnit.Grad, token.Substring(0, token.Length - 4));
        if (token.EndsWith("rad")) return (CssUnit.Rad, token.Substring(0, token.Length - 3));
        if (token.EndsWith("turn")) return (CssUnit.Turn, token.Substring(0, token.Length - 4));
        if (token.EndsWith("deg")) return (CssUnit.Deg, token.Substring(0, token.Length - 3));
        return (CssUnit.None, token);
    }
}
