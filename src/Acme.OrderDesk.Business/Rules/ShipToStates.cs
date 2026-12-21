using System.Collections.ObjectModel;

namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-3: the ten states an order can ship to.</summary>
    internal static class ShipToStates
    {
        public static readonly ReadOnlyCollection<string> All =
            new ReadOnlyCollection<string>(new[] { "AK", "AZ", "CA", "CO", "FL", "HI", "NY", "OR", "TX", "WA" });
    }
}
