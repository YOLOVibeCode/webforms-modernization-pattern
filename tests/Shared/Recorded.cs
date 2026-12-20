using System;
using System.IO;
using System.Text;
using Xunit;

namespace Acme.Testing
{
    /// <summary>
    /// Compares long text with what was recorded from the legacy code. When they differ, the text the
    /// code produced is written to an "actual" folder next to the test assembly, so the whole value
    /// can be read (CI keeps that folder) instead of the few characters an assertion message shows.
    /// </summary>
    internal static class Recorded
    {
        public static void Equal(string expected, string actual, string name)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                Save(name, actual);
            Assert.Equal(expected, actual);
        }

        public static void Equal(byte[] expected, byte[] actual, string name)
        {
            string expectedHex = BitConverter.ToString(expected);
            string actualHex = BitConverter.ToString(actual);
            if (expectedHex != actualHex)
                Save(name, actualHex);
            Assert.Equal(expectedHex, actualHex);
        }

        /// <summary>A file from tests/Recorded: values written down from a run on .NET Framework 4.8.</summary>
        public static string Text(string name)
        {
            return File.ReadAllText(PathOf(name)).Replace("\r\n", "\n");
        }

        public static string[] Lines(string name)
        {
            return File.ReadAllLines(PathOf(name));
        }

        public static byte[] Bytes(string name)
        {
            return File.ReadAllBytes(PathOf(name));
        }

        private static string PathOf(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, "Recorded", name);
        }

        public static void Save(string name, string actual)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "actual");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name), actual ?? "(null)", new UTF8Encoding(false));
        }
    }
}
