using System;
using System.Data;
using Acme.Testing;
using Xunit;

namespace Acme.Data.Tests
{
    public class CsvExportTests : IDisposable
    {
        private readonly CultureScope _culture = new CultureScope("en-US");

        public void Dispose()
        {
            _culture.Dispose();
        }

        private static DataTable Orders()
        {
            DataTable orders = new DataTable();
            orders.Columns.Add("OrderNumber", typeof(string));
            orders.Columns.Add("Customer", typeof(string));
            orders.Columns.Add("Lines", typeof(long));
            orders.Columns.Add("Total", typeof(double));
            orders.Columns.Add("Discount", typeof(decimal));
            orders.Columns.Add("Placed", typeof(DateTime));
            orders.Columns.Add("Shipped", typeof(bool));
            orders.Columns.Add("Notes", typeof(string));
            orders.Rows.Add("SO-202612-0001", "Baker & Sons Hardware", 2L, 278.33, 16.63m, new DateTime(2026, 12, 21, 13, 5, 0), true, "Leave at loading dock B.");
            orders.Rows.Add("SO-202612-0002", "O'Brien Builders, Inc.", 1L, 0.1 * 3, 0.00m, new DateTime(2026, 12, 1), false, "Said \"call first\"");
            orders.Rows.Add("SO-202612-0003", "  Oak-Ridge Tools  ", 3L, 4.2 * 3, DBNull.Value, DBNull.Value, DBNull.Value, "line one\r\nline two");
            return orders;
        }

        [Fact]
        public void ToCsv_writes_a_header_and_one_line_per_row_ending_in_CR_LF()
        {
            string expected =
                "OrderNumber,Customer,Lines,Total,Discount,Placed,Shipped,Notes\r\n" +
                "SO-202612-0001,Baker & Sons Hardware,2,278.33,16.63,12/21/2026 1:05:00 PM,True,Leave at loading dock B.\r\n" +
                "SO-202612-0002,\"O'Brien Builders, Inc.\",1,0.3,0.00,12/1/2026 12:00:00 AM,False,\"Said \"\"call first\"\"\"\r\n" +
                "SO-202612-0003,  Oak-Ridge Tools  ,3,12.6,,,,\"line one\r\nline two\"\r\n";

            Recorded.Equal(expected, CsvExport.ToCsv(Orders()), "orders.csv");
        }

        [Fact]
        public void ToCsv_writes_numbers_and_dates_the_way_the_current_culture_does()
        {
            using (new CultureScope("de-DE"))
            {
                string[] lines = CsvExport.ToCsv(Orders()).Split(new[] { "\r\n" }, StringSplitOptions.None);

                // a decimal comma is a comma, so the field is quoted
                Assert.Equal("SO-202612-0001,Baker & Sons Hardware,2,\"278,33\",\"16,63\",21.12.2026 13:05:00,True,Leave at loading dock B.", lines[1]);
            }
        }

        [Fact]
        public void ToCsv_quotes_a_column_name_that_needs_it()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Name, first");
            table.Columns.Add("Size \"L\"");
            table.Rows.Add("a", "b");

            Assert.Equal("\"Name, first\",\"Size \"\"L\"\"\"\r\na,b\r\n", CsvExport.ToCsv(table));
        }

        [Fact]
        public void ToCsv_of_a_table_without_rows_is_the_header_alone()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Id");
            table.Columns.Add("Name");

            Assert.Equal("Id,Name\r\n", CsvExport.ToCsv(table));
        }

        [Fact]
        public void ToCsv_of_a_table_without_columns_is_one_empty_line()
        {
            Assert.Equal("\r\n", CsvExport.ToCsv(new DataTable()));
        }

        [Fact]
        public void ToCsv_needs_a_table()
        {
            Assert.Throws<NullReferenceException>(() => CsvExport.ToCsv(null));
        }

        // The bytes the browser downloads. Excel on the order desk's PCs opens them as Windows-1252.
        [Theory]
        [InlineData("Caf\u00E9", "43-61-66-E9")]               // e-acute is one byte
        [InlineData("\u20AC5", "80-35")]                       // euro sign
        [InlineData("a\u2014b", "61-97-62")]                   // em dash
        [InlineData("\u201Cquoted\u201D", "93-71-75-6F-74-65-64-94")]
        [InlineData("\u03A9", "4F")]                           // Greek capital omega becomes a Latin O
        [InlineData("\u0101", "61")]                           // a with macron becomes a plain a
        [InlineData("\u4E2D", "3F")]                           // a Chinese character becomes a question mark
        public void ToBytes_writes_Windows_1252_and_replaces_what_does_not_fit(string value, string expectedHex)
        {
            DataTable table = new DataTable();
            table.Columns.Add("N");
            table.Rows.Add(value);

            byte[] bytes = CsvExport.ToBytes(table);

            // skip the header "N" CR LF and drop the trailing CR LF
            Assert.Equal(expectedHex, BitConverter.ToString(bytes, 3, bytes.Length - 5));
        }

        [Fact]
        public void ToBytes_has_no_byte_order_mark()
        {
            byte[] bytes = CsvExport.ToBytes(Orders());

            Assert.Equal((byte)'O', bytes[0]);
            Assert.Equal(CsvExport.ToCsv(Orders()).Length, bytes.Length);    // one byte per character
        }
    }
}
