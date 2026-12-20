using System;
using System.Linq;
using Acme.Common;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Web
{
    public partial class Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            DeskFigures figures = Services.DeskFigures.Read();

            lblOpenOrders.Text = figures.OpenOrders.ToString();
            lblOnHold.Text = figures.OnHold.ToString();
            lblMonthToDate.Text = Money.Format(figures.MonthToDate);

            if (figures.LastMonth == 0)
            {
                lblTrend.Text = "no sales last month";
            }
            else
            {
                double change = figures.Change;
                lblTrend.Text = (change > 0 ? "+" : "") + Math.Round(change).ToString() + "% vs last month";
            }

            // credit watch: who is close to, or over, their limit
            gvCredit.DataSource = Services.CreditWatch.Rows()
                .Select(row => new
                {
                    row.Name,
                    row.CreditLimit,
                    row.OpenBalance,
                    row.Used,
                    Flag = row.Flag == CreditFlag.OverLimit ? "OVER LIMIT" : (row.Flag == CreditFlag.NearLimit ? "NEAR LIMIT" : ""),
                })
                .ToList();
            gvCredit.DataBind();

            // low stock, with a suggested reorder
            gvLowStock.DataSource = Services.ReorderList.Rows();
            gvLowStock.DataBind();
        }
    }
}
