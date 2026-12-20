namespace Acme.Common
{
    /// <summary>Display helpers for physical quantities.</summary>
    public static class Units
    {
        /// <summary>Formats a shipping weight for display, for example "12.6 lb".</summary>
        public static string FormatWeight(double pounds)
        {
            return pounds.ToString() + " lb";
        }
    }
}
