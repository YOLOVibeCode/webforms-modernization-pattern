using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>
    /// The order .NET Framework 4.8 gives text under en-US, ignoring case, kana type and width, on any
    /// platform. .NET Framework compares text with Windows' rules; .NET 10 compares it with ICU's,
    /// which differ: ICU puts O'Brien Builders before Oakridge Fasteners, Windows after it.
    /// <para>
    /// Each code unit has weights, recorded from .NET Framework in LegacyTextOrder.txt. Two strings
    /// are compared by their primary weights first (the letters), then by their diacritic weights
    /// (the accents), then by their kana, then by the punctuation that Windows' word sort sets aside
    /// (hyphens and apostrophes, with their places), and last by how many combining marks follow no
    /// letter. SiteTextOrderTests holds this class to comparisons recorded from .NET Framework.
    /// </para>
    /// <para>
    /// Where it gives another answer (findings.md, Phase 3): a combining mark that follows no letter,
    /// three or more combining marks on one letter, and old Hangul, whose jamo Windows puts together
    /// into syllables.
    /// </para>
    /// </summary>
    internal static class LegacyTextOrder
    {
        public static int Compare(string x, string y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            Key a = KeyOf(x), b = KeyOf(y);
            int answer = CompareLists(a.Primary, b.Primary);
            if (answer == 0) answer = CompareLists(a.Diacritics, b.Diacritics);
            if (answer == 0) answer = CompareLists(a.Kana, b.Kana);
            if (answer == 0) answer = CompareLists(a.Punctuation, b.Punctuation);
            if (answer == 0) answer = a.LooseMarks.CompareTo(b.LooseMarks);
            return answer;
        }

        private sealed class Key
        {
            public readonly List<byte> Primary = new List<byte>();
            public readonly List<int> Diacritics = new List<int>();
            public readonly List<byte> Kana = new List<byte>();
            public readonly List<byte> Punctuation = new List<byte>();
            public int LooseMarks;
        }

        private static Key KeyOf(string text)
        {
            var key = new Key();
            var small = new List<byte>();       // per kana: C4 when small, C6 when not
            var repeats = new List<byte>();     // per repeated kana: its place and the kind of repeat
            int kana = 0;
            byte[] repeatable = null;           // what a repeat mark repeats
            Run repeatableKana = null;          // the kana it repeats, if it is one
            bool markAttaches = false;          // a combining mark here belongs to the character before it
            int looseWeight = 0;                // marks that follow no letter: their weight goes to the next one
            byte[] previous = null;             // the primary weight of the code unit just before, if a letter

            foreach (char unit in UnitsOf(text))
            {
                Run run = Find(unit);
                byte kind = run == null ? Ignored : run.Kind;
                byte[] letter = null;
                switch (kind)
                {
                    case Ignored:
                        break;

                    case Punctuation:
                    {
                        int place = (-(key.Primary.Count / 2) - 1) & 0xFFFF;
                        key.Punctuation.Add((byte)(place >> 8));
                        key.Punctuation.Add((byte)place);
                        key.Punctuation.Add((byte)(run.Weight >> 8));
                        key.Punctuation.Add((byte)run.Weight);
                        repeatable = new[] { (byte)0x06, (byte)(run.Weight >> 8) };
                        repeatableKana = null;
                        markAttaches = false;
                        break;
                    }

                    case Mark:
                        if (markAttaches)
                        {
                            key.Diacritics[key.Diacritics.Count - 1] += run.Weight;
                        }
                        else
                        {
                            looseWeight += run.Weight;
                            key.LooseMarks++;
                        }
                        break;

                    case Letter:
                    case PrivateUse:
                    {
                        byte[] primary = PrimaryOf(run, unit);
                        if (previous != null && IsVowelJamo(previous) && IsFinalJamo(primary))
                        {
                            // A final consonant joins the vowel before it: one weight for the two.
                            key.Primary[key.Primary.Count - 1] = primary[7];
                            break;
                        }
                        letter = primary;
                        key.Primary.AddRange(primary);
                        int first = key.Diacritics.Count;
                        int slots = SlotsOf(primary);
                        for (int slot = 0; slot < slots; slot++)
                            key.Diacritics.Add(slot < run.Diacritics.Length ? run.Diacritics[slot] : 2);
                        if (looseWeight != 0 && slots > 0)
                        {
                            key.Diacritics[first] += looseWeight;
                            looseWeight = 0;
                        }
                        markAttaches = slots > 0;
                        repeatableKana = null;
                        if (primary.Length == 2) repeatable = primary;
                        else if (primary.Length == 4 && primary[0] == 0xFD) repeatable = new[] { (byte)0x05, primary[2] };
                        else if (primary.Length == 3) repeatable = new[] { primary[0], primary[1] };
                        else repeatable = null;
                        break;
                    }

                    case KanaLetter:
                    {
                        key.Primary.AddRange(run.Primary);
                        int first = key.Diacritics.Count;
                        key.Diacritics.AddRange(run.Diacritics);
                        if (looseWeight != 0)
                        {
                            key.Diacritics[first] += looseWeight;
                            looseWeight = 0;
                        }
                        small.Add(run.Flag ? (byte)0xC4 : (byte)0xC6);
                        kana++;
                        repeatable = run.Primary;
                        repeatableKana = run;
                        markAttaches = true;
                        break;
                    }

                    case Repeat:
                        if (repeatable == null)
                        {
                            key.Primary.Add(0xFF);
                            key.Primary.Add(0xFF);
                            markAttaches = false;
                        }
                        else
                        {
                            byte[] entry = repeatableKana != null && run.Flag ? repeatableKana.Vowel : repeatable;
                            key.Primary.AddRange(entry);
                            key.Diacritics.Add(run.Weight + looseWeight);
                            looseWeight = 0;
                            if (repeatableKana != null)
                            {
                                small.Add(repeatableKana.Flag ? (byte)0xC4 : (byte)0xC6);
                                kana++;
                                repeats.Add((byte)(0x02 + kana - 1));
                                repeats.Add(run.Flag ? (byte)0x05 : (byte)0x04);
                            }
                            repeatable = entry;
                            markAttaches = true;
                        }
                        break;
                }
                previous = letter;
            }

            if (looseWeight != 0) key.Diacritics.Add(looseWeight);
            while (key.Diacritics.Count > 0 && key.Diacritics[key.Diacritics.Count - 1] == 2)
                key.Diacritics.RemoveAt(key.Diacritics.Count - 1);
            if (kana > 0)
            {
                int smallCount = small.Count;
                while (smallCount > 0 && small[smallCount - 1] == 0xC6) smallCount--;
                key.Kana.AddRange(small.GetRange(0, smallCount));
                key.Kana.Add(0xFF);
                key.Kana.AddRange(repeats);
                key.Kana.Add(0x02);
                for (int i = 0; i < kana; i++) key.Kana.Add(0xC4);
                key.Kana.Add(0xFF);
                for (int i = 0; i < kana; i++) key.Kana.Add(0xC4);
                key.Kana.Add(0xFF);
            }
            return key;
        }

        /// <summary>
        /// The code units as the comparison sees them: the two kana digraphs stand for the two kana
        /// they are made of, and variation selectors 17 to 256 (U+E0100 to U+E01EF) are not there.
        /// </summary>
        private static List<char> UnitsOf(string text)
        {
            var units = new List<char>(text.Length);
            for (int at = 0; at < text.Length; at++)
            {
                char unit = text[at];
                if (unit == '\uDB40' && at + 1 < text.Length && text[at + 1] >= '\uDD00' && text[at + 1] <= '\uDDEF')
                {
                    at++;
                }
                else if (unit == '\u309F')
                {
                    units.Add('\u3088');
                    units.Add('\u308A');
                }
                else if (unit == '\u30FF')
                {
                    units.Add('\u30B3');
                    units.Add('\u30C8');
                }
                else
                {
                    units.Add(unit);
                }
            }
            return units;
        }

        // A vowel's weight ends in 2. A final consonant's weight is that of the vowel A (U+1161,
        // ...03 FF 02) with its own last byte, which is never 2.
        private static bool IsVowelJamo(byte[] primary)
        {
            return IsMedialOrFinalJamo(primary) && primary[7] == 2;
        }

        private static bool IsFinalJamo(byte[] primary)
        {
            return IsMedialOrFinalJamo(primary) && primary[5] == 3 && primary[7] != 2;
        }

        private static bool IsMedialOrFinalJamo(byte[] primary)
        {
            return primary.Length == 8 && primary[0] == 0xEC && primary[1] == 0x97 && primary[2] == 0xFF && primary[3] == 0xFF && primary[4] == 0xFF;
        }

        // How many characters a primary weight stands for, each with a diacritic weight of its own.
        private static int SlotsOf(byte[] primary)
        {
            if (primary.Length == 3) return 0;                          // private use
            if (primary.Length == 4 && primary[0] == 0xFD) return 1;    // an ideograph
            if (primary.Length == 8) return 1;                          // a conjoining jamo
            return primary.Length / 2;
        }

        private static byte[] PrimaryOf(Run run, char unit)
        {
            if (run.Kind == PrivateUse)
            {
                int n = unit - 0xE000, k = n / 4;
                return new[] { (byte)(0xA9 + k / 254), (byte)(2 + k % 254), (byte)(2 + 0x41 * (n % 4)) };
            }
            int steps = run.Step == 1 ? unit - run.First : run.Step == 2 ? (unit - run.First) / 2 : 0;
            if (steps == 0) return run.Primary;
            byte[] primary = (byte[])run.Primary.Clone();
            for (int at = primary.Length - 1; steps > 0 && at >= 0; at--)
            {
                int value = primary[at] - 2 + steps;
                primary[at] = (byte)(2 + value % 254);
                steps = value / 254;
            }
            return primary;
        }

        private static int CompareLists(List<byte> a, List<byte> b)
        {
            int common = Math.Min(a.Count, b.Count);
            for (int i = 0; i < common; i++)
                if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
            return a.Count.CompareTo(b.Count);
        }

        private static int CompareLists(List<int> a, List<int> b)
        {
            int common = Math.Min(a.Count, b.Count);
            for (int i = 0; i < common; i++)
                if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
            return a.Count.CompareTo(b.Count);
        }

        // The table.

        private const byte Ignored = 0, Mark = 1, Punctuation = 2, Repeat = 3, KanaLetter = 4, Letter = 5, PrivateUse = 6;

        private sealed class Run
        {
            public int First;
            public int Last;
            public byte Kind;
            public byte[] Primary;          // the weight of the run's first code unit
            public int Step;                // 0: the same weight; 1: one more each code unit; 2: one more every second
            public int[] Diacritics;        // one for each character the primary weight stands for
            public int Weight;              // a mark's or a repeat's diacritic; punctuation's weight
            public bool Flag;               // a small kana; a repeat that takes the vowel of a kana
            public byte[] Vowel;            // a kana's vowel
        }

        private static readonly Lazy<Run[]> Runs = new Lazy<Run[]>(Load);

        private static Run Find(char unit)
        {
            Run[] runs = Runs.Value;
            int low = 0, high = runs.Length - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                if (unit < runs[middle].First) high = middle - 1;
                else if (unit > runs[middle].Last) low = middle + 1;
                else return runs[middle];
            }
            return null;
        }

        private static Run[] Load()
        {
            var runs = new List<Run>();
            using (Stream stream = typeof(LegacyTextOrder).Assembly.GetManifestResourceStream("Acme.OrderDesk.Adapters.LegacyTextOrder.txt"))
            using (var reader = new StreamReader(stream))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] fields = line.Split(' ');
                    var run = new Run { Diacritics = new int[0] };
                    int dash = fields[0].IndexOf('-');
                    run.First = Hex(dash < 0 ? fields[0] : fields[0].Substring(0, dash));
                    run.Last = dash < 0 ? run.First : Hex(fields[0].Substring(dash + 1));
                    switch (fields[1])
                    {
                        case "L":
                        {
                            run.Kind = Letter;
                            string primary = fields[2];
                            if (primary.EndsWith("+", StringComparison.Ordinal)) run.Step = 1;
                            else if (primary.EndsWith("/", StringComparison.Ordinal)) run.Step = 2;
                            run.Primary = Bytes(run.Step == 0 ? primary : primary.Substring(0, primary.Length - 1));
                            if (fields.Length > 3) run.Diacritics = Weights(fields[3]);
                            break;
                        }
                        case "K":
                            run.Kind = KanaLetter;
                            run.Primary = Bytes(fields[2]);
                            run.Diacritics = fields[3] == "-" ? new[] { 2 } : Weights(fields[3]);
                            run.Vowel = run.Primary;
                            for (int i = 4; i < fields.Length; i++)
                            {
                                if (fields[i] == "S") run.Flag = true;
                                else run.Vowel = Bytes(fields[i]);
                            }
                            break;
                        case "M":
                            run.Kind = Mark;
                            run.Weight = Hex(fields[2]);
                            break;
                        case "P":
                            run.Kind = Punctuation;
                            run.Weight = Hex(fields[2]);
                            break;
                        case "R":
                            run.Kind = Repeat;
                            run.Weight = Hex(fields[2]);
                            run.Flag = fields.Length > 3 && fields[3] == "V";
                            break;
                        case "X":
                            run.Kind = PrivateUse;
                            break;
                        default:
                            throw new InvalidDataException("LegacyTextOrder.txt: " + line);
                    }
                    runs.Add(run);
                }
            }
            return runs.ToArray();
        }

        private static int Hex(string digits)
        {
            return int.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }

        private static byte[] Bytes(string digits)
        {
            var bytes = new byte[digits.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = (byte)Hex(digits.Substring(i * 2, 2));
            return bytes;
        }

        private static int[] Weights(string dotted)
        {
            string[] parts = dotted.Split('.');
            var weights = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                weights[i] = Hex(parts[i]);
            return weights;
        }
    }
}
