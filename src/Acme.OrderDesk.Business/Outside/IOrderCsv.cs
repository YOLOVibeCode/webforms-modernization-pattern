namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// The same search as <see cref="IOrderSearch"/>, as a CSV file: every column of the search, in
    /// the server's ANSI code page. A search the database cannot run throws the database's exception.
    /// </summary>
    public interface IOrderCsv
    {
        byte[] Export(string status, string nameContains);
    }
}
