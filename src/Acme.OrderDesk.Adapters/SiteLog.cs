using System;
using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Adapters
{
    /// <summary>The site's daily log file, written by <see cref="Log"/>.</summary>
    public sealed class SiteLog : IActivityLog, IFailureLog
    {
        public void Info(string message)
        {
            Log.Info(message);
        }

        public void Error(string message, Exception ex)
        {
            Log.Error(message, ex);
        }
    }
}
