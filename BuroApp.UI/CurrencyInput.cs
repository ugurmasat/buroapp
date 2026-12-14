using System.Globalization;
using System.Windows.Controls;

namespace BuroApp.UI;

public static class CurrencyInput
{
    private static readonly CultureInfo TrCulture = new("tr-TR");

    public static string Format(decimal value) => value.ToString("N2", TrCulture) + " TL";

    public static bool TryParse(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var cleaned = text.Replace("TL", "", StringComparison.OrdinalIgnoreCase).Trim();

        if (decimal.TryParse(cleaned, NumberStyles.Number, TrCulture, out value)) return true;
        if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value)) return true;
        return false;
    }

    // TextBox'a yazarken düzenlenebilir, alandan çıkınca formatlı gösterim ekler
    public static void Attach(TextBox box)
    {
        box.GotFocus += (_, _) =>
        {
            if (TryParse(box.Text, out var v))
                box.Text = v == 0 ? "" : v.ToString("0.##", TrCulture);
            box.SelectAll();
        };

        box.LostFocus += (_, _) =>
        {
            if (TryParse(box.Text, out var v))
                box.Text = Format(v);
        };
    }
}