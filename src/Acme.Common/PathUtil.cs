using System;
using System.IO;
using System.Web;

namespace Acme.Common
{
    /// <summary>Turns "~/..." application paths from config files into physical paths.</summary>
    public static class PathUtil
    {
        public static string Resolve(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("~"))
                return path;

            HttpContext context = HttpContext.Current;
            if (context != null)
                return context.Server.MapPath(path);

            string relative = path.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relative);
        }
    }
}
