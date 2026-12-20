using System;

namespace Acme.Common
{
    /// <summary>String helpers used on screens, in e-mail and in the log.</summary>
    public static class TextUtil
    {
        /// <summary>Returns the first line of a block of text, trimmed.</summary>
        public static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int end = text.IndexOf("\n");
            if (end < 0) return text.Trim();
            return text.Substring(0, end).Trim();
        }

        /// <summary>Shortens text to at most <paramref name="max"/> characters, ending in "..." when cut.</summary>
        public static string Truncate(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Length <= max) return text;
            return text.Substring(0, max - 3) + "...";
        }

        /// <summary>Date and time the way every Acme screen and e-mail shows it, for example "12/21/2026 1:05 PM".</summary>
        public static string Stamp(DateTime value)
        {
            return value.ToString("g");
        }
    }
}
