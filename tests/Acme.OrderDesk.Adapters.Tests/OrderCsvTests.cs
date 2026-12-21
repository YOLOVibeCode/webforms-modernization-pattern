using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Acme.OrderDesk.Business;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class OrderCsvTests : SeededDatabase
    {
        // Windows-1252: the ANSI code page of the servers the site runs on (findings.md, Phase 1),
        // which Encoding.Default is on .NET Framework there. On .NET 10 Encoding.Default is UTF-8.
#if NETFRAMEWORK
        private static readonly Encoding Ansi = Encoding.GetEncoding(1252);
#else
        private static readonly Encoding Ansi = CodePagesEncodingProvider.Instance.GetEncoding(1252);
#endif

        private readonly IOrderCsv _csv = new OrderCsv();

        private string[] Lines(string status, string nameContains)
        {
            return Ansi.GetString(_csv.Export(status, nameContains)).Split(new[] { "\r\n" }, StringSplitOptions.None);
        }

        /// <summary>The ids of the orders in the file: the lines that start a row.</summary>
        private string[] Ids(string status, string nameContains)
        {
            return Lines(status, nameContains).Where(l => Regex.IsMatch(l, @"^\d+,SO-")).Select(l => l.Split(',')[0]).ToArray();
        }

        [Fact]
        public void Every_column_of_the_search_newest_first()
        {
            string[] lines = Lines("", "");

            Assert.Equal("Id,OrderNumber,OrderDate,Customer,Status,Total,Notes", lines[0]);
            Assert.StartsWith("7,SO-", lines[1]);
            Assert.EndsWith(",O'Brien Builders,HOLD,1281.65,Second order this month. Check with credit.", lines[1]);
            Assert.EndsWith(",Oak-Ridge Tools,NEW,280.83,\"Leave at loading dock B.", lines[3]);
            Assert.Equal("Call Dana before delivery.\"", lines[4]);
            Assert.EndsWith(",St. Mary's School District,CANCELLED,1484.1,Cancelled by the district: budget freeze.", lines[7]);
            Assert.Equal(10, lines.Length);
            Assert.Equal("", lines[9]);
        }

        [Fact]
        public void In_the_server_s_ANSI_code_page()
        {
            byte[] bytes = _csv.Export("APPROVED", "Royale");
            string text = Ansi.GetString(bytes);

            Assert.Contains("Caf\u00e9 Royale Supply", text);
            Assert.Equal(text.Length, bytes.Length);   // one byte for each character, the \u00e9 too: not UTF-8
        }

        [Fact]
        public void The_same_search_as_the_list()
        {
            Assert.Equal(new[] { "7", "6", "5", "4", "3", "2", "1" }, Ids("", ""));
            Assert.Equal(new[] { "5" }, Ids("", " Oak "));
            Assert.Equal(new[] { "6", "4" }, Ids("APPROVED", ""));
            Assert.Equal(new[] { "7", "4" }, Ids("", "O'Brien"));
        }
    }
}
