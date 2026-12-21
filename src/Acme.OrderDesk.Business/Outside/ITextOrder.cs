namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// The order the site's culture gives text, ignoring case, kana type and width: the comparison a
    /// DataView makes of a text column. Which characters count for how much is the platform's
    /// business, and .NET Framework and .NET 10 do not agree on it.
    /// </summary>
    public interface ITextOrder
    {
        /// <summary>Less than zero when x comes first, zero when the two count as the same, more than zero when y comes first.</summary>
        int Compare(string x, string y);
    }
}
