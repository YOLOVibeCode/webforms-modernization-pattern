<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="Acme.OrderDesk.Web.Default" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Dashboard</h1>
    <table class="kpi">
        <tr>
            <td><span class="kpi-label">Open orders</span><asp:Label ID="lblOpenOrders" runat="server" CssClass="kpi-value" /></td>
            <td><span class="kpi-label">On credit hold</span><asp:Label ID="lblOnHold" runat="server" CssClass="kpi-value" /></td>
            <td><span class="kpi-label">Sales this month</span><asp:Label ID="lblMonthToDate" runat="server" CssClass="kpi-value" /></td>
            <td><span class="kpi-label">Trend</span><asp:Label ID="lblTrend" runat="server" CssClass="kpi-value" /></td>
        </tr>
    </table>

    <h2>Credit watch</h2>
    <asp:GridView ID="gvCredit" runat="server" AutoGenerateColumns="false" CssClass="grid" EmptyDataText="No customer has an open balance.">
        <Columns>
            <asp:BoundField DataField="Name" HeaderText="Customer" />
            <asp:BoundField DataField="CreditLimit" HeaderText="Limit" DataFormatString="{0:C}" />
            <asp:BoundField DataField="OpenBalance" HeaderText="Open balance" DataFormatString="{0:C}" />
            <asp:BoundField DataField="Used" HeaderText="Used" DataFormatString="{0:0.0}%" />
            <asp:BoundField DataField="Flag" HeaderText="" />
        </Columns>
    </asp:GridView>

    <h2>Low stock</h2>
    <asp:GridView ID="gvLowStock" runat="server" AutoGenerateColumns="false" CssClass="grid" EmptyDataText="Nothing is running low.">
        <Columns>
            <asp:BoundField DataField="Sku" HeaderText="SKU" />
            <asp:BoundField DataField="Name" HeaderText="Item" />
            <asp:BoundField DataField="UnitsInStock" HeaderText="In stock" />
            <asp:BoundField DataField="Reorder" HeaderText="Suggested reorder" />
        </Columns>
    </asp:GridView>
</asp:Content>
