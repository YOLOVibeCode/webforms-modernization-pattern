namespace Acme.OrderDesk.ViewModels;

/// <summary>
/// The two checks ASP.NET made on every value a browser posted to the Web Forms site, before any
/// of the site's code ran: a value a list did not offer was refused (event validation), and so was
/// text that looks like markup (request validation). The business library was never given either,
/// and it relies on that: it reads any customer or product by its id, the closed account and the
/// discontinued products too, and the Web Forms order page writes the promo code as HTML. The
/// view models make the same checks on every value that comes from the view.
/// </summary>
internal static class Posted
{
    /// <summary>Refuses a value the list did not offer.</summary>
    public static void Offered(string value, IEnumerable<string> offered, string what)
    {
        if (!offered.Contains(value, StringComparer.Ordinal))
            throw new RefusedValueException("The " + what + " \"" + Shorter(value) + "\" was not one of the choices offered.");
    }

    /// <summary>Refuses text that looks like markup.</summary>
    public static void Text(string? value, string what)
    {
        if (value != null && LooksLikeMarkup(value))
            throw new RefusedValueException("The " + what + " looks like markup: \"" + Shorter(value) + "\".");
    }

    /// <summary>ASP.NET's rule: a "&lt;" followed by an ASCII letter, "!", "/" or "?", or a "&amp;" followed by "#".</summary>
    public static bool LooksLikeMarkup(string text)
    {
        for (int i = 0; i < text.Length - 1; i++)
        {
            char next = text[i + 1];
            if (text[i] == '<' && (next is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '!' or '/' or '?'))
                return true;
            if (text[i] == '&' && next == '#')
                return true;
        }
        return false;
    }

    private static string Shorter(string value) => value.Length <= 40 ? value : value[..40] + "...";
}

/// <summary>A value from the view that the Web Forms site would have refused. Nothing was done with it.</summary>
public sealed class RefusedValueException(string message) : Exception(message);
