namespace Acme.OrderDesk.Business
{
    /// <summary>What an export came to: the file, or why the search behind it failed.</summary>
    public sealed class CsvResult
    {
        private CsvResult(byte[] bytes, string error)
        {
            Bytes = bytes;
            Error = error;
        }

        /// <summary>Null when the search failed.</summary>
        public byte[] Bytes { get; private set; }

        /// <summary>The database's message when the search failed; otherwise null.</summary>
        public string Error { get; private set; }

        public static CsvResult Done(byte[] bytes)
        {
            return new CsvResult(bytes, null);
        }

        public static CsvResult Failed(string error)
        {
            return new CsvResult(null, error);
        }
    }
}
