using System.Globalization;

namespace Portail3R.Helpers;

public static class CoordonneesHelper
{
    public static bool TryParse(string? texte, out double lat, out double lon)
    {
        lat = lon = 0;
        if (string.IsNullOrWhiteSpace(texte)) return false;

        var t = texte.Replace("(", "").Replace(")", "").Replace("[", "").Replace("]", "").Trim();
        string[] parts = t.Contains(';')
            ? t.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            : t.Count(c => c == ',') == 1
                ? t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                : t.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2) return false;

        return double.TryParse(parts[0].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out lat)
            && double.TryParse(parts[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out lon)
            && lat is >= -90 and <= 90 && lon is >= -180 and <= 180;
    }
}
