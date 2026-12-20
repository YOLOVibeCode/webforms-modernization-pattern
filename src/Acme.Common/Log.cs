using System;
using System.IO;
#if NETFRAMEWORK
using System.Web;
#endif

namespace Acme.Common
{
    /// <summary>
    /// Appends to a daily text file. Inside a web application the file goes under ~/App_Data/logs
    /// and each line carries the role of the signed-in user.
    /// </summary>
    public static class Log
    {
        private static readonly object Gate = new object();

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", message + " :: " + ex);
        }

        /// <summary>Folder the log is written to.</summary>
        public static string Directory
        {
            get { return PathUtil.Resolve(AppConfig.Get("Log.Directory", "~/App_Data/logs")); }
        }

        private static void Write(string level, string message)
        {
            try
            {
                string directory = Directory;
                System.IO.Directory.CreateDirectory(directory);
                string file = Path.Combine(directory, DateTime.Now.ToString("yyyyMMdd") + ".log");
                string line = TextUtil.Stamp(DateTime.Now) + " [" + level + "] " + CurrentUser() + ": " + message
#if NETFRAMEWORK
                    + Environment.NewLine;
#else
                    + "\r\n";     // a log line has always ended in CR LF; on Linux Environment.NewLine is LF alone
#endif
                lock (Gate)
                {
                    File.AppendAllText(file, line);
                }
            }
            catch
            {
                // logging must never take the site down
            }
        }

        private static string CurrentUser()
        {
#if NETFRAMEWORK
            HttpContext context = HttpContext.Current;
            if (context != null && context.Session != null && context.Session["Role"] != null)
                return (string)context.Session["Role"];
            return Environment.UserName;
#else
            // No System.Web on .NET 10: the host says who the request is for.
            ICurrentUser user = HostServices.CurrentUser;
            string name = user == null ? null : user.Name;
            return name ?? Environment.UserName;
#endif
        }
    }
}
