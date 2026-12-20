namespace Acme.Common
{
    /// <summary>Display helpers for physical quantities.</summary>
    public static class Units
    {
        /// <summary>Formats a shipping weight for display, for example "12.6 lb".</summary>
        public static string FormatWeight(double pounds)
        {
#if NETFRAMEWORK
            return pounds.ToString() + " lb";
#else
            // .NET 10 would write 0.1 * 3 as "0.30000000000000004 lb".
            return LegacyFormat.Number(pounds) + " lb";
#endif
        }
    }
}
