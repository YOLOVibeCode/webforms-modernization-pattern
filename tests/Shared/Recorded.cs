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

        public static void Save(string name, string actual)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "actual");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name), actual ?? "(null)", new UTF8Encoding(false));
        }
    }
}
