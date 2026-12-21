using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Acme.OrderDesk.Business.Tests
{
    // The recorder for Phase 3 (tools/nls/README.md): writes what .NET Framework 4.8 answers when it
    // compares and upper-cases text under en-US, into actual/nls next to the test assembly. It is in
    // no project; copy it into tests/Acme.OrderDesk.Business.Tests to run it.
    public class RecordNls
    {
        private const CompareOptions DataView = CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

        private static readonly CultureInfo EnUs = new CultureInfo("en-US", false);
        private static readonly CompareInfo Ci = EnUs.CompareInfo;

        private static string Hex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) sb.Append(b.ToString("X2"));
            return sb.ToString();
        }

        private static string Units(string s)
        {
            var sb = new StringBuilder(s.Length * 4);
            foreach (char c in s) sb.Append(((int)c).ToString("X4"));
            return sb.ToString();
        }

        private static string Key(string s, CompareOptions o)
        {
            return Hex(Ci.GetSortKey(s, o).KeyData);
        }

        private static int Sign(int v)
        {
            return v < 0 ? -1 : v > 0 ? 1 : 0;
        }

        private static int KeySign(string a, string b)
        {
            return Sign(SortKey.Compare(Ci.GetSortKey(a, DataView), Ci.GetSortKey(b, DataView)));
        }

        [Fact]
        public void Record()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "actual", "nls");
            Directory.CreateDirectory(dir);

            File.WriteAllText(Path.Combine(dir, "about.txt"), string.Join("\n", new[]
            {
                "OS: " + Environment.OSVersion,
                "CLR: " + Environment.Version,
                "Framework: " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                "SortVersion: " + Ci.Version.FullVersion + " " + Ci.Version.SortId,
                "LCID: " + Ci.LCID + " Name: " + Ci.Name,
                "Is64: " + Environment.Is64BitProcess,
                "Options: " + DataView,
            }) + "\n");

            // 1. Every code unit alone, under the DataView options and under None.
            using (var w = new StreamWriter(Path.Combine(dir, "units.txt")))
            {
                for (int u = 0; u <= 0xFFFF; u++)
                {
                    string s = ((char)u).ToString();
                    w.Write(u.ToString("X4"));
                    w.Write('\t');
                    w.Write(Key(s, DataView));
                    w.Write('\t');
                    w.Write(Key(s, CompareOptions.None));
                    w.Write('\n');
                }
            }

            // 2. Every code unit after "a" and before "a".
            using (var w = new StreamWriter(Path.Combine(dir, "context.txt")))
            {
                for (int u = 0; u <= 0xFFFF; u++)
                {
                    string c = ((char)u).ToString();
                    w.Write(u.ToString("X4"));
                    w.Write('\t');
                    w.Write(Key("a" + c, DataView));
                    w.Write('\t');
                    w.Write(Key(c + "a", DataView));
                    w.Write('\n');
                }
            }

            // 3. Every code point above the BMP, consecutive equal keys as one range.
            using (var w = new StreamWriter(Path.Combine(dir, "supplementary.txt")))
            {
                string runKey = null;
                int runStart = 0;
                for (int cp = 0x10000; cp <= 0x110000; cp++)
                {
                    string key = cp <= 0x10FFFF ? Key(char.ConvertFromUtf32(cp), DataView) : null;
                    if (key != runKey)
                    {
                        if (runKey != null) w.Write(runStart.ToString("X6") + "\t" + (cp - 1).ToString("X6") + "\t" + runKey + "\n");
                        runKey = key;
                        runStart = cp;
                    }
                }
            }

            // 4. Pairs inside scripts whose characters depend on their neighbors.
            using (var w = new StreamWriter(Path.Combine(dir, "sequences.txt")))
            {
                var sets = new List<int[]>
                {
                    Range(0x3041, 0x30FF),              // hiragana and katakana with marks
                    Range(0xFF66, 0xFF9F),              // halfwidth katakana
                    Range(0x0E01, 0x0E5B),              // Thai
                    Range(0x0E81, 0x0EDF),              // Lao
                    Range(0x1100, 0x11FF),              // Hangul jamo
                    Range(0x0300, 0x036F).Concat(new[] { 0x61, 0x41, 0xE6, 0xC6, 0x2D, 0x27, 0x20, 0x31, 0x3B1, 0x430, 0xDF, 0x152 }).ToArray(),
                    Range(0x0900, 0x097F),              // Devanagari
                    Range(0x0590, 0x05FF).Concat(Range(0x0600, 0x06FF)).ToArray(),
                };
                var seen = new HashSet<string>();
                foreach (int[] set in sets)
                    foreach (int x in set)
                        foreach (int y in set)
                        {
                            string s = ((char)x).ToString() + (char)y;
                            if (seen.Add(s)) w.Write(Units(s) + "\t" + Key(s, DataView) + "\n");
                        }
                // Jamo syllables: leading + vowel (+ trailing).
                for (int l = 0x1100; l <= 0x1112; l++)
                    for (int v = 0x1161; v <= 0x1175; v++)
                    {
                        string lv = ((char)l).ToString() + (char)v;
                        w.Write(Units(lv + "a") + "\t" + Key(lv + "a", DataView) + "\n");
                        for (int t = 0x11A8; t <= 0x11C2; t += 3)
                        {
                            string lvt = lv + (char)t;
                            w.Write(Units(lvt) + "\t" + Key(lvt, DataView) + "\n");
                        }
                    }
            }

            // 5. Random strings, their keys, and comparisons with a neighbor and with a near copy.
            var random = new Random(20261220);
            var corpus = new List<string>();
            for (int i = 0; i < 40000; i++) corpus.Add(RandomText(random));
            foreach (string name in Names()) corpus.Add(name);
            using (var w = new StreamWriter(Path.Combine(dir, "corpus.txt")))
                foreach (string s in corpus) w.Write(Units(s) + "\t" + Key(s, DataView) + "\n");

            using (var w = new StreamWriter(Path.Combine(dir, "pairs.txt")))
            {
                for (int i = 1; i < corpus.Count; i++)
                    Pair(w, corpus[i - 1], corpus[i]);
                for (int i = 0; i < corpus.Count; i++)
                    Pair(w, corpus[i], Near(random, corpus[i]));
                string[] names = Names();
                for (int i = 0; i < names.Length; i++)
                    for (int j = i + 1; j < names.Length; j++)
                        Pair(w, names[i], names[j]);
            }

            // 6. Upper case under en-US, where it changes the text.
            using (var w = new StreamWriter(Path.Combine(dir, "upper.txt")))
            {
                for (int u = 0; u <= 0xFFFF; u++)
                {
                    string s = ((char)u).ToString();
                    string up = s.ToUpper(EnUs);
                    if (up != s) w.Write(u.ToString("X4") + "\t" + Units(up) + "\n");
                }
                for (int cp = 0x10000; cp <= 0x10FFFF; cp++)
                {
                    string s = char.ConvertFromUtf32(cp);
                    string up = s.ToUpper(EnUs);
                    if (up != s) w.Write(cp.ToString("X6") + "\t" + Units(up) + "\n");
                }
            }

            // 7. The seeded names, as a DataView sorts them.
            var table = new DataTable { Locale = EnUs };
            table.Columns.Add("Name", typeof(string));
            foreach (string name in Names()) table.Rows.Add(name);
            var view = new DataView(table) { Sort = "Name ASC" };
            File.WriteAllLines(Path.Combine(dir, "dataview.txt"), view.Cast<DataRowView>().Select(r => Units((string)r["Name"])).ToArray());
        }

        private static void Pair(StreamWriter w, string a, string b)
        {
            w.Write(Units(a) + "\t" + Units(b) + "\t" + Sign(Ci.Compare(a, b, DataView)) + "\t" + KeySign(a, b) + "\n");
        }

        private static int[] Range(int first, int last)
        {
            return Enumerable.Range(first, last - first + 1).ToArray();
        }

        private static readonly int[][] Pools =
        {
            // first, last, weight
            new[] { 0x61, 0x7A, 30 }, new[] { 0x41, 0x5A, 15 }, new[] { 0x30, 0x39, 6 }, new[] { 0x20, 0x20, 8 },
            new[] { 0x21, 0x2F, 6 }, new[] { 0x3A, 0x40, 3 }, new[] { 0x5B, 0x60, 3 }, new[] { 0x7B, 0x7E, 2 },
            new[] { 0x27, 0x27, 4 }, new[] { 0x2D, 0x2D, 4 }, new[] { 0x00, 0x1F, 1 }, new[] { 0x7F, 0x9F, 1 },
            new[] { 0xA0, 0xFF, 6 }, new[] { 0x100, 0x24F, 4 }, new[] { 0x250, 0x2FF, 1 }, new[] { 0x300, 0x36F, 5 },
            new[] { 0x370, 0x3FF, 2 }, new[] { 0x400, 0x4FF, 2 }, new[] { 0x590, 0x5FF, 1 }, new[] { 0x600, 0x6FF, 1 },
            new[] { 0x900, 0x97F, 1 }, new[] { 0xE00, 0xE7F, 2 }, new[] { 0xE80, 0xEFF, 1 }, new[] { 0x1100, 0x11FF, 1 },
            new[] { 0x1E00, 0x1EFF, 2 }, new[] { 0x2000, 0x206F, 4 }, new[] { 0x20A0, 0x20CF, 1 }, new[] { 0x2100, 0x218F, 1 },
            new[] { 0x3000, 0x303F, 1 }, new[] { 0x3040, 0x30FF, 3 }, new[] { 0x3130, 0x318F, 1 }, new[] { 0x4E00, 0x9FFF, 2 },
            new[] { 0xAC00, 0xD7A3, 2 }, new[] { 0xD800, 0xDFFF, 1 }, new[] { 0xE000, 0xF8FF, 1 }, new[] { 0xFB00, 0xFB4F, 1 },
            new[] { 0xFE00, 0xFE0F, 1 }, new[] { 0xFE30, 0xFE6F, 1 }, new[] { 0xFF00, 0xFFEF, 2 }, new[] { 0xFFF0, 0xFFFF, 1 },
            new[] { 0x0000, 0xFFFF, 2 },
            // above the BMP, written as a surrogate pair
            new[] { 0x1F300, 0x1FAFF, 1 }, new[] { 0x20000, 0x2A6DF, 1 }, new[] { 0x1D400, 0x1D7FF, 1 }, new[] { 0x10000, 0x10FFFF, 1 },
        };

        private static readonly int TotalWeight = Pools.Sum(p => p[2]);

        private static string RandomCharacter(Random random)
        {
            int pick = random.Next(TotalWeight);
            foreach (int[] pool in Pools)
            {
                if (pick < pool[2])
                {
                    int cp = pool[0] + random.Next(pool[1] - pool[0] + 1);
                    return cp > 0xFFFF ? char.ConvertFromUtf32(cp) : ((char)cp).ToString();
                }
                pick -= pool[2];
            }
            throw new InvalidOperationException();
        }

        private static string RandomText(Random random)
        {
            int length = 1 + random.Next(10);
            var sb = new StringBuilder();
            for (int i = 0; i < length; i++) sb.Append(RandomCharacter(random));
            return sb.ToString();
        }

        private static string Near(Random random, string s)
        {
            int at = random.Next(s.Length + 1);
            switch (random.Next(10))
            {
                case 0: return s.Insert(at, "-");
                case 1: return s.Insert(at, "'");
                case 2: return s.Insert(at, ((char)(0x300 + random.Next(0x70))).ToString());
                case 3: return s.Insert(at, " ");
                case 4: return s.Insert(at, random.Next(2) == 0 ? "\u00AD" : "\u200B");
                case 5: return s.Insert(at, RandomCharacter(random));
                case 6: return s.Length == 0 ? "a" : s.Remove(Math.Min(at, s.Length - 1), 1);
                case 7:
                    {
                        if (s.Length < 2) return s + s;
                        int i = Math.Min(at, s.Length - 2);
                        return s.Substring(0, i) + s[i + 1] + s[i] + s.Substring(i + 2);
                    }
                case 8:
                    {
                        if (s.Length == 0) return "A";
                        int i = Math.Min(at, s.Length - 1);
                        char c = s[i];
                        char d = char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c);
                        return s.Substring(0, i) + d + s.Substring(i + 1);
                    }
                default: return s + RandomCharacter(random);
            }
        }

        private static string[] Names()
        {
            return new[]
            {
                "Baker & Sons Hardware", "Caf\u00e9 Royale Supply", "Kodiak Outfitters", "Oakridge Fasteners", "Oak-Ridge Tools",
                "O'Brien Builders", "St. Mary's School District", "O'Brien", "Obrien", "OBrien", "O Brien", "O-Brien", "Oak Ridge",
                "Oakridge", "Oak-Ridge", "oak-ridge", "Oak--Ridge", "Oak'Ridge", "co-op", "coop", "Co-Op", "co op", "Mc Donald",
                "McDonald", "Mac-Donald", "MacDonald", "A & B", "A&B", "A+B", "A B", "AB", "3M", "Three M", "\u00c6r\u00f8", "Aero",
                "Stra\u00dfe", "Strasse", "na\u00efve", "naive", "Zo\u00eb", "Zoe", "Smith-Jones", "Smith Jones", "Smithjones",
                "D'Angelo", "Dangelo", "D Angelo", "l'Or\u00e9al", "Loreal", "L'Oreal", "Caf\u00e9", "Cafe", "cafe", "CAFE",
                "Cafe\u0301", "\u00c5ngstr\u00f6m AB", "Angstrom AB", "\uff21\uff23\uff2d\uff25", "ACME", "acme", "Ace\u3000", "Ace",
                "zeta", "Zulu", "\u00e4lv", "alv", "ab", "a b", "a-b", "a'b", "a_b", "a.b", "a,b", "a/b", "1st Choice", "#1 Choice",
                "First Choice", "-Dash", "'Quote", "Dash-", "Quote'", "x-y-z", "xy-z", "x-yz", "xyz", "\u2018Curly\u2019", "Curly",
                "En\u2013Dash", "En-Dash", "Em\u2014Dash", "Non\u2011Breaking", "Soft\u00adHyphen", "SoftHyphen", "Zero\u200bWidth",
                "ZeroWidth", "\u00d1and\u00fa", "Nandu", "\u0130stanbul", "Istanbul", "\u0131stanbul", "\u03a9mega", "Omega",
                "\u041c\u043e\u0441\u043a\u0432\u0430", "Moskva", "\u6771\u4eac", "\u30c8\u30a6\u30ad\u30e7\u30a6", "\u3068\u3046\u304d\u3087\u3046",
                "\uc11c\uc6b8", "\u0e01\u0e23\u0e38\u0e07\u0e40\u0e17\u0e1e", "", " ", "-", "'", "--", "''",
            };
        }
    }
}
