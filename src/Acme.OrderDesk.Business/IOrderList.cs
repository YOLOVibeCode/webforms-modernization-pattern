namespace Acme.OrderDesk.Business
{
    /// <summary>LIST-1 to LIST-4: finding orders and exporting what was found.</summary>
    public interface IOrderList
    {
        /// <summary>The status as the drop-down has it (empty for any) and the search text as typed.</summary>
        OrderListResult Find(string status, string nameContains);

        CsvResult Export(string status, string nameContains);
    }
}
