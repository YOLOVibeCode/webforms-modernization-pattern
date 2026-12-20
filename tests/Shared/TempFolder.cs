using System;
using System.IO;

namespace Acme.Testing
{
    /// <summary>An empty folder that exists for one test.</summary>
    internal sealed class TempFolder : IDisposable
    {
        public TempFolder()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "acme-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; private set; }

        public string File(string name)
        {
            return System.IO.Path.Combine(Path, name);
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch (IOException)
            {
                // a file is still open; the operating system clears the temp folder eventually
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
