using System;
using System.Globalization;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    public class TextUtilTests
    {
        [Theory]
        [InlineData(null, "")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        [InlineData("one line", "one line")]
        [InlineData("  padded  ", "padded")]
        [InlineData("first\nsecond", "first")]
        [InlineData("first\r\nsecond", "first")]
        [InlineData("first\n", "first")]
        [InlineData("  first  \r\n  second  ", "first")]
        [InlineData("\nsecond", "")]                           // an empty first line stays empty
        [InlineData("\r\n", "")]
        [InlineData("first\rsecond", "first\rsecond")]         // a bare carriage return does not end a line
        [InlineData("first\n\nthird", "first")]
        public void FirstLine_returns_the_text_before_the_first_line_feed_trimmed(string text, string expected)
        {
            using (new CultureScope("en-US"))
                Assert.Equal(expected, TextUtil.FirstLine(text));
        }

        [Theory]
        [InlineData(null, 10, "")]
        [InlineData("", 10, "")]
        [InlineData("", 0, "")]
        [InlineData("short", 10, "short")]
        [InlineData("12345", 5, "12345")]                      // exactly the limit: left alone
        [InlineData("123456", 5, "12...")]
        [InlineData("Leave at loading dock B.", 10, "Leave a...")]
        [InlineData("abcdefghij", 3, "...")]
        public void Truncate_keeps_the_limit_including_the_three_dots(string text, int max, string expected)
        {
            Assert.Equal(expected, TextUtil.Truncate(text, max));
        }

        [Fact]
        public void Truncate_counts_an_emoji_as_two_characters_and_can_cut_it_in_half()
        {
            string emoji = "\uD83D\uDE00";

            Assert.Equal("ab" + emoji + "cd", TextUtil.Truncate("ab" + emoji + "cd", 6));
            Assert.Equal("ab\uD83D...", TextUtil.Truncate("ab" + emoji + "cdx", 6));
        }

        [Theory]
        [InlineData("abcd", 2)]
        [InlineData("a", 0)]
        [InlineData("a", -1)]
        public void Truncate_fails_when_the_limit_leaves_no_room_for_the_dots(string text, int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TextUtil.Truncate(text, max));
        }

        [Theory]
        [InlineData("2026-12-21T13:05:00", "12/21/2026 1:05 PM")]
        [InlineData("2026-12-21T13:05:59", "12/21/2026 1:05 PM")]      // seconds are dropped, not rounded
        [InlineData("2026-12-21T00:00:00", "12/21/2026 12:00 AM")]
        [InlineData("2026-12-21T12:00:00", "12/21/2026 12:00 PM")]
        [InlineData("2026-01-02T09:07:00", "1/2/2026 9:07 AM")]        // no leading zeros
        [InlineData("0001-01-01T00:00:00", "1/1/0001 12:00 AM")]
        [InlineData("9999-12-31T23:59:59", "12/31/9999 11:59 PM")]
        public void Stamp_writes_the_short_date_and_time_under_the_culture_the_site_runs_in(string value, string expected)
        {
            DateTime moment = DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.None);

            using (new CultureScope("en-US"))
                Assert.Equal(expected, TextUtil.Stamp(moment));
        }

        [Fact]
        public void Stamp_does_not_convert_between_time_zones()
        {
            DateTime utc = new DateTime(2026, 12, 21, 13, 5, 0, DateTimeKind.Utc);

            using (new CultureScope("en-US"))
                Assert.Equal("12/21/2026 1:05 PM", TextUtil.Stamp(utc));
        }

        [Fact]
        public void Stamp_follows_the_current_culture()
        {
            DateTime moment = new DateTime(2026, 12, 21, 13, 5, 0);

            using (new CultureScope("de-DE"))
            {
                Assert.Equal(moment.ToString("g", CultureInfo.CurrentCulture), TextUtil.Stamp(moment));
                Assert.StartsWith("21.12.2026", TextUtil.Stamp(moment));
            }
        }
    }
}
