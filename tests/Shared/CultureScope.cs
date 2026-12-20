using System;
using System.Globalization;

namespace Acme.Testing
{
    /// <summary>
    /// Runs a block of a test under a named culture, the way Web.config pins the legacy site to en-US.
    /// The culture is created without the user's overrides, so a test sees the culture as the runtime
    /// defines it and not as this machine's Region settings have customized it.
    /// </summary>
    internal sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
        private readonly CultureInfo _uiCulture = CultureInfo.CurrentUICulture;

        public CultureScope(string name)
        {
#if NETFRAMEWORK
            CultureInfo culture = new CultureInfo(name, false);
#else
            // On .NET 10 the platform's own en-US is not the one the site was written for. A host
            // installs the en-US that Acme.Common keeps (LegacyCulture), and so does a test.
            CultureInfo culture = name == "en-US" ? Acme.Common.LegacyCulture.EnUS : new CultureInfo(name, false);
#endif
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _uiCulture;
        }
    }
}
