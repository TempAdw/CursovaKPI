using System;
using System.Globalization;
using System.Text;

/// <summary>
/// Перетворює сітку id плиток на короткий текст і назад (кодування серіями).
/// "0*45 3 3 7*2" означає: плитка 0 сорок п'ять разів, потім 3, 3, потім плитка 7 двічі.
/// Сітка читається рядок за рядком, нижній рядок першим. Id плиток — 0 або більше (0 = порожньо).
/// </summary>
public static class TileCodec
{
    public static string Encode(int[] tiles)
    {
        StringBuilder text = new StringBuilder();
        int i = 0;
        while (i < tiles.Length)
        {
            int id = tiles[i];
            int run = 1;
            while (i + run < tiles.Length && tiles[i + run] == id)
                run++;

            if (text.Length > 0) text.Append(' ');
            text.Append(id.ToString(CultureInfo.InvariantCulture));
            if (run > 1) text.Append('*').Append(run.ToString(CultureInfo.InvariantCulture));

            i += run;
        }
        return text.ToString();
    }

    // Повертає false, якщо текст пошкоджено або він не описує рівно cellCount клітинок.
    // tiles ніколи не буває null: після збою це просто порожня сітка.
    public static bool TryDecode(string text, int cellCount, out int[] tiles)
    {
        tiles = new int[cellCount];
        if (string.IsNullOrEmpty(text)) return false;

        int filled = 0;
        foreach (string token in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = token.Split('*');
            if (parts.Length > 2) return false;

            int id;
            int run = 1;
            if (!TryParseNumber(parts[0], out id)) return false;
            if (parts.Length == 2 && (!TryParseNumber(parts[1], out run) || run < 1)) return false;
            if (run > cellCount - filled) return false;

            for (int k = 0; k < run; k++)
                tiles[filled++] = id;
        }
        return filled == cellCount;
    }

    private static bool TryParseNumber(string text, out int value)
    {
        // NumberStyles.None: лише цифри, тож жодні знаки чи пробіли не проскочать
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
