using System.Collections.Generic;
using System.Globalization;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// Compares text the way a DataView sorts a text column of a DataTable that keeps its defaults:
    /// the culture's rules, ignoring case, kana type and width, and ignoring trailing spaces (also
    /// ideographic ones). A null comes first.
    /// </summary>
    internal sealed class DataViewTextOrder : IComparer<string>
    {
        private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

        private readonly CompareInfo _compare;

        public DataViewTextOrder(CultureInfo culture)
        {
            _compare = culture.CompareInfo;
        }

        public int Compare(string x, string y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return _compare.Compare(x, 0, LengthWithoutTrailingSpaces(x), y, 0, LengthWithoutTrailingSpaces(y), Options);
        }

        private static int LengthWithoutTrailingSpaces(string text)
        {
            int length = text.Length;
            while (length > 0 && (text[length - 1] == ' ' || text[length - 1] == '\u3000'))
                length--;
            return length;
        }
    }
}
