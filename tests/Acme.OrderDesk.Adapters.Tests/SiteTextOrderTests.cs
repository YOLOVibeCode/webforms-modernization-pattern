using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Acme.OrderDesk.Business;
using Acme.Testing;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SiteTextOrderTests
    {
        private static int Sign(string x, string y)
        {
            using (new CultureScope("en-US"))
            {
                int answer = ((ITextOrder)new SiteTextOrder()).Compare(x, y);
                return answer < 0 ? -1 : answer > 0 ? 1 : 0;
            }
        }

        [Fact]
        public void Case_width_and_kana_type_do_not_count()
        {
            Assert.Equal(0, Sign("Cafe", "CAFE"));
            Assert.Equal(0, Sign("\uff21\uff23\uff2d\uff25", "acme"));
            Assert.Equal(0, Sign("\u3042\u3044", "\u30a2\u30a4"));
        }

        [Fact]
        public void Accents_count_after_the_letters()
        {
            Assert.Equal(-1, Sign("Cafe", "Caf\u00e9"));
            Assert.Equal(-1, Sign("Caf\u00e9", "Cafes"));
            Assert.Equal(0, Sign("Caf\u00e9", "Cafe\u0301"));
        }

        [Fact]
        public void A_hyphen_or_an_apostrophe_counts_only_when_the_letters_are_the_same()
        {
            // Windows' word sort, which .NET Framework uses: O'Brien comes after Oakridge.
            Assert.Equal(1, Sign("O'Brien", "Oakridge"));
            Assert.Equal(1, Sign("Oak-Ridge", "Oakridge"));
            Assert.Equal(-1, Sign("Oak-Ridge", "Oakridges"));
        }

        [Fact]
        public void Characters_the_comparison_looks_past_do_not_count()
        {
            Assert.Equal(0, Sign("Oak\u00adridge", "Oakridge"));
        }

        [Fact]
        public void Compares_each_recorded_pair_the_way_dotNET_Framework_did()
        {
            // On .NET Framework this asks the platform, and so checks the recording; on .NET 10 it
            // checks the weights the adapter carries (LegacyTextOrder) against the same recording.
            var wrong = new List<string>();
            int pairs = 0;
            foreach (string line in File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Recorded", "text-order.en-US.net48.txt")))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] fields = line.Split('\t');
                string first = Unescape(fields[0]), second = Unescape(fields[2]);
                int recorded = fields[1] == "<" ? -1 : fields[1] == ">" ? 1 : 0;
                pairs++;
                if (Sign(first, second) != recorded || Sign(second, first) != -recorded)
                    wrong.Add(line);
            }

            Assert.Equal(638, pairs);
            Assert.True(wrong.Count == 0, wrong.Count + " pairs compared otherwise, the first: " + string.Join(" | ", wrong.GetRange(0, Math.Min(3, wrong.Count))));
        }

        private static string Unescape(string text)
        {
            var unescaped = new StringBuilder(text.Length);
            for (int at = 0; at < text.Length; at++)
            {
                if (text[at] == '\\' && at + 5 < text.Length && text[at + 1] == 'u')
                {
                    unescaped.Append((char)int.Parse(text.Substring(at + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
                    at += 5;
                }
                else
                {
                    unescaped.Append(text[at]);
                }
            }
            return unescaped.ToString();
        }
    }
}
