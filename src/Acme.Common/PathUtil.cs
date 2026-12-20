using System;
using System.IO;
#if NETFRAMEWORK
using System.Web;
#endif

namespace Acme.Common
{
    /// <summary>Turns "~/..." application paths from config files into physical paths.</summary>
    public static class PathUtil
    {
        public static string Resolve(string path)
        {
#if NETFRAMEWORK
            if (string.IsNullOrEmpty(path) || !path.StartsWith("~"))
                return path;

            HttpContext context = HttpContext.Current;
            if (context != null)
                return context.Server.MapPath(path);

            string relative = path.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relative);
#else
            // "Starts with" follows the culture's rules for comparing text, and .NET 10 has other
            // rules than .NET Framework. LegacyComparison answers as .NET Framework does.
            if (string.IsNullOrEmpty(path) || !LegacyComparison.StartsWithTilde(path))
                return path;

            // No System.Web on .NET 10: the host says which folder "~" stands for.
            IApplicationRoot application = HostServices.ApplicationRoot;
            string root = application == null ? AppDomain.CurrentDomain.BaseDirectory : application.Path;
            string relative = path.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            RefuseIllegalCharacters(root);
            RefuseIllegalCharacters(relative);
            return Path.Combine(root, relative);
#endif
        }

#if !NETFRAMEWORK
        // Path.Combine on .NET Framework refuses the characters Windows does not allow in a path.
        // On .NET 10 it combines whatever it is given, on every operating system.
        private static void RefuseIllegalCharacters(string path)
        {
            if (path == null) return;
            foreach (char c in path)
            {
                if (c == '"' || c == '<' || c == '>' || c == '|' || c < ' ')
                    throw new ArgumentException("Illegal characters in path.");
            }
        }
#endif
    }
}
