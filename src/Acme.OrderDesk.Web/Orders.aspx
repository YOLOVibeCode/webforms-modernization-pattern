<%@ Page Title="Orders" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Orders.aspx.cs" Inherits="Acme.OrderDesk.Web.Orders" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Orders</h1>
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />
    <fieldset>
        <legend>Find</legend>
        Status
        <asp:DropDownList ID="ddlStatus" runat="server">
            <asp:ListItem Value="">(any)</asp:ListItem>
            <asp:ListItem Value="NEW">NEW</asp:ListItem>
            <asp:ListItem Value="HOLD">HOLD</asp:ListItem>
            <asp:ListItem Value="APPROVED">APPROVED</asp:ListItem>
            <asp:ListItem Value="SHIPPED">SHIPPED</asp:ListItem>
            <asp:ListItem Value="CANCELLED">CANCELLED</asp:ListItem>
        </asp:DropDownList>
        Customer name contains
        <asp:TextBox ID="txtSearch" runat="server" Width="160" />
        <asp:Button ID="btnFilter" runat="server" Text="Find" OnClick="btnFilter_Click" />
        <asp:Button ID="btnExport" runat="server" Text="Export CSV" OnClick="btnExport_Click" />
    </fieldset>
    <asp:Label ID="lblCount" runat="server" CssClass="hint" />
    <asp:GridView ID="gvOrders" runat="server" AutoGenerateColumns="false" CssClass="grid" OnRowDataBound="gvOrders_RowDataBound" EmptyDataText="No orders match.">
        <Columns>
            <asp:HyperLinkField DataNavigateUrlFields="Id" DataNavigateUrlFormatString="OrderDetail.aspx?id={0}" DataTextField="OrderNumber" HeaderText="Order" />
            <asp:TemplateField HeaderText="Placed">
                <ItemTemplate><asp:Label ID="lblPlaced" runat="server" /></ItemTemplate>
            </asp:TemplateField>
            <asp:BoundField DataField="Customer" HeaderText="Customer" />
            <asp:BoundField DataField="Status" HeaderText="Status" />
            <asp:TemplateField HeaderText="Total">
                <ItemTemplate><asp:Label ID="lblRowTotal" runat="server" /></ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Flag">
                <ItemTemplate><asp:Label ID="lblFlag" runat="server" CssClass="flag" /></ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Notes">
                <ItemTemplate><asp:Label ID="lblNotes" runat="server" /></ItemTemplate>
            </asp:TemplateField>
        </Columns>
    </asp:GridView>
</asp:Content>
