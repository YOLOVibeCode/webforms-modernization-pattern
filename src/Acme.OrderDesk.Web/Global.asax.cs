using System;
using System.IO;
using Acme.Common;
using Acme.Data;

namespace Acme.OrderDesk.Web
{
    public class Global : System.Web.HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            string appData = Server.MapPath("~/App_Data");
            bool created = DbInstaller.EnsureCreated(Path.Combine(appData, "schema.sql"), Path.Combine(appData, "seed.sql"));
            Log.Info("OrderDesk started" + (created ? " (database created)" : ""));
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception ex = Server.GetLastError();
            if (ex != null)
                Log.Error("Unhandled error on " + Request.RawUrl, ex);
        }
    }
}
