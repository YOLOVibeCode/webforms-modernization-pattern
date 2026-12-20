using System;
using System.Globalization;
using System.Text;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// Two members compare text by the culture's rules without saying so: PathUtil.Resolve asks
    /// path.StartsWith("~") and TextUtil.FirstLine asks text.IndexOf("\n"). To those rules some
    /// characters are not there at all, and which ones is up to the runtime. FirstLine also trims,
    /// and what counts as white space is the runtime's list too.
    /// <para>
    /// This puts each of the 65,536 UTF-16 code units next to the character the member looks for and
    /// lists the ones for which the answer is not what comparing character by character gives. The
    /// list was recorded on .NET Framework 4.8.
    /// </para>
    /// </summary>
    public class ComparisonTests
    {
        [Fact]
        public void Every_character_next_to_a_tilde_or_a_line_feed_is_treated_the_way_that_was_recorded()
        {
            using (new CultureScope("en-US"))
                Recorded.Equal(Recorded.Text("comparison.en-US.net48.txt"), Describe(), "comparison.en-US.txt");
        }

        private static string Describe()
        {
            StringBuilder text = new StringBuilder();
            text.Append("Each UTF-16 code unit c, put next to the character a member looks for. Culture: en-US.\n");
            text.Append("Listed are the code units for which the answer is not the one that comparing character\n");
            text.Append("by character gives. In an answer, <c> stands for the code unit.\n");

            Section(text, "PathUtil.Resolve(c + \"~/x\") takes the path for an application path, though \"~\" is not its first character",
                c => c != '~' && Taken(c + "~/x") ? "" : null);

            Section(text, "PathUtil.Resolve(\"~\" + c + \"/x\") leaves the path alone, though \"~\" is its first character",
                c => Taken("~" + c + "/x") ? null : "");

            Section(text, "TextUtil.FirstLine(c + \"a\" + c) is not <c>a<c>: c is white space to it, or ends the line",
                c => c == '\n' ? null : Unless(TextUtil.FirstLine(c + "a" + c), c + "a" + c, c));

            Section(text, "TextUtil.FirstLine(\"a\" + c + \"\\nb\") is not a<c> (a, when c is white space)",
                c => c == '\n' ? null : Unless(TextUtil.FirstLine("a" + c + "\nb"), IsWhiteSpace(c) ? "a" : "a" + c, c));

            Section(text, "TextUtil.FirstLine(\"a\\n\" + c + \"b\") is not a",
                c => c == '\n' ? null : Unless(TextUtil.FirstLine("a\n" + c + "b"), "a", c));

            return text.ToString();
        }

        private static bool Taken(string path)
        {
            try
            {
                return PathUtil.Resolve(path) != path;
            }
            catch (ArgumentException)
            {
                return true;        // taken, and then refused for a character a path may not hold
            }
        }

        // What FirstLine itself takes for white space on this runtime.
        private static bool IsWhiteSpace(char c)
        {
            return TextUtil.FirstLine(c + "a" + c) == "a";
        }

        private static string Unless(string answer, string characterByCharacter, char c)
        {
            return answer == characterByCharacter ? null : "is " + Show(answer, c);
        }

        private static string Show(string answer, char c)
        {
            if (answer.Length == 0) return "(empty)";
            StringBuilder shown = new StringBuilder();
            foreach (char each in answer)
            {
                if (each == c) shown.Append("<c>");
                else if (each == '\n') shown.Append("\\n");
                else if (each < ' ' || each > '~') shown.Append("\\u").Append(((int)each).ToString("X4", CultureInfo.InvariantCulture));
                else shown.Append(each);
            }
            return shown.ToString();
        }

        // One line for each run of code units that share an answer.
        private static void Section(StringBuilder text, string title, Func<char, string> answer)
        {
            text.Append('\n').Append(title).Append('\n');
            int count = 0, first = 0;
            string running = null;
            for (int code = 0; code <= 0x10000; code++)
            {
                string now = code == 0x10000 ? null : answer((char)code);
                if (now != null) count++;
                if (now != null && now == running) continue;

                if (running != null)
                {
                    text.Append("  ").Append(first.ToString("X4", CultureInfo.InvariantCulture));
                    if (code - 1 > first) text.Append('-').Append((code - 1).ToString("X4", CultureInfo.InvariantCulture));
                    if (running.Length > 0) text.Append("  ").Append(running);
                    text.Append('\n');
                }
                running = now;
                first = code;
            }
            text.Append(count == 0 ? "  (none)\n" : "  (" + count.ToString(CultureInfo.InvariantCulture) + " code units)\n");
        }
    }
}
