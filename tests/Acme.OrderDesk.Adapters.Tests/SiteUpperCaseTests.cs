using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Acme.OrderDesk.Business;
using Acme.Testing;
using Xunit;

namespace Acme.OrderDesk.Adapters.Tests
{
    public class SiteUpperCaseTests
    {
        private static string Upper(string text)
        {
            using (new CultureScope("en-US"))
            {
                return ((IUpperCase)new SiteUpperCase()).ToUpper(text);
            }
        }

        [Fact]
        public void Upper_cases_letters_and_leaves_the_rest()
        {
            Assert.Equal("SAVE10", Upper("save10"));
            Assert.Equal("CAF\u00c9 \u0391\u0392\u0393 \u0410\u0411", Upper("caf\u00e9 \u03b1\u03b2\u03b3 \u0430\u0431"));
            // One letter to one letter: the sharp s stays as it is.
            Assert.Equal("STRA\u00dfE", Upper("stra\u00dfe"));
        }

        [Fact]
        public void The_dotless_i_and_the_long_s_have_a_latin_upper_case()
        {
            Assert.Equal("I", Upper("\u0131"));
            Assert.Equal("S", Upper("\u017f"));
        }

        [Fact]
        public void Upper_cases_each_character_the_way_that_was_recorded()
        {
            // Every UTF-16 code unit and every supplementary character, alone. On .NET Framework this
            // asks the platform; on .NET 10 it checks the table the adapter carries (LegacyUpperCase).
            var recorded = new Dictionary<int, int>();
            foreach (string line in File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Recorded", "upper-case.en-US.net48.txt")))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] fields = line.Split(' ');
                recorded.Add(Hex(fields[0]), Hex(fields[1]));
            }

            var wrong = new List<string>();
            using (new CultureScope("en-US"))
            {
                IUpperCase upperCase = new SiteUpperCase();
                for (int character = 0; character <= 0x10FFFF; character++)
                {
                    bool surrogate = character >= 0xD800 && character <= 0xDFFF;
                    string text = surrogate ? ((char)character).ToString() : char.ConvertFromUtf32(character);
                    int upper;
                    string expected = !surrogate && recorded.TryGetValue(character, out upper) ? char.ConvertFromUtf32(upper) : text;
                    if (upperCase.ToUpper(text) != expected) wrong.Add(character.ToString("X4", CultureInfo.InvariantCulture));
                }
            }

            Assert.Equal(1031, recorded.Count);
            Assert.True(wrong.Count == 0, wrong.Count + " characters upper-cased otherwise, the first: " + string.Join(" ", wrong.GetRange(0, Math.Min(10, wrong.Count))));
        }

        private static int Hex(string digits)
        {
            return int.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }
    }
}
