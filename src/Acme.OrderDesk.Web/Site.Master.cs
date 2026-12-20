using System;
using System.Web.UI;
using Acme.Common;

namespace Acme.OrderDesk.Web
{
    public partial class SiteMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["Role"] == null)
                Session["Role"] = "Clerk";
            if (!IsPostBack)
                ddlRole.SelectedValue = (string)Session["Role"];

            lblFooter.Text = "Acme OrderDesk " + typeof(SiteMaster).Assembly.GetName().Version.ToString(2)
                + " | " + TextUtil.Stamp(DateTime.Now);
        }

        protected void ddlRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            Session["Role"] = ddlRole.SelectedValue;
            Response.Redirect(Request.RawUrl);
        }
    }
}
