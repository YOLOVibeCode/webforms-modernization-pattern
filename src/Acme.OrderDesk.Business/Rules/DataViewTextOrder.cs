using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Compares text the way a DataView sorts a text column of a DataTable that keeps its defaults:
    /// the culture's rules, ignoring case, kana type and width (<see cref="ITextOrder"/>), and
    /// ignoring trailing spaces (also ideographic ones). A null comes first.
    /// </summary>
    internal sealed class DataViewTextOrder : IComparer<string>
    {
        private readonly ITextOrder _order;

        public DataViewTextOrder(ITextOrder order)
        {
            _order = order;
        }

        public int Compare(string x, string y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return _order.Compare(WithoutTrailingSpaces(x), WithoutTrailingSpaces(y));
        }

        private static string WithoutTrailingSpaces(string text)
        {
            int length = text.Length;
            while (length > 0 && (text[length - 1] == ' ' || text[length - 1] == '\u3000'))
                length--;
            return length == text.Length ? text : text.Substring(0, length);
        }
    }
}
