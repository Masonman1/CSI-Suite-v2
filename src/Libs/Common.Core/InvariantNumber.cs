using System.Globalization;

namespace Common.Core;

public static class InvariantNumber
{
    public static string Text(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    public static bool TryRead(string stored, out double value)
    {
        return double.TryParse(stored, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }
}
