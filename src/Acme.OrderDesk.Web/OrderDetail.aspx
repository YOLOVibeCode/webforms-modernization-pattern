<%@ Page Title="Order" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="OrderDetail.aspx.cs" Inherits="Acme.OrderDesk.Web.OrderDetail" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Order <asp:Label ID="lblOrderNumber" runat="server" /></h1>
    <asp:Label ID="lblAction" runat="server" CssClass="error" EnableViewState="false" />

    <asp:Panel ID="pnlOrder" runat="server">
        <table class="grid">
            <tr><th>Customer</th><td><asp:Label ID="lblCustomer" runat="server" /></td></tr>
            <tr><th>Placed</th><td><asp:Label ID="lblPlaced" runat="server" /></td></tr>
            <tr><th>Status</th><td><asp:Label ID="lblStatus" runat="server" /></td></tr>
            <tr><th>Ship to</th><td><asp:Label ID="lblShipTo" runat="server" /></td></tr>
            <tr><th>Shipping</th><td><asp:Label ID="lblShipDate" runat="server" /></td></tr>
            <tr><th>Promo code</th><td><asp:Label ID="lblPromo" runat="server" /></td></tr>
            <tr><th>Notes</th><td><asp:Label ID="lblNotes" runat="server" /></td></tr>
        </table>

        <asp:GridView ID="gvLines" runat="server" AutoGenerateColumns="false" CssClass="grid">
            <Columns>
                <asp:BoundField DataField="Sku" HeaderText="SKU" />
                <asp:BoundField DataField="Name" HeaderText="Item" />
                <asp:BoundField DataField="Quantity" HeaderText="Qty" />
                <asp:BoundField DataField="UnitPrice" HeaderText="Unit price" DataFormatString="{0:C}" />
                <asp:BoundField DataField="DiscountPct" HeaderText="Qty break %" />
                <asp:BoundField DataField="LineTotal" HeaderText="Line total" DataFormatString="{0:C}" />
            </Columns>
        </asp:GridView>

        <div class="totals">
            <table>
                <tr><td>Merchandise</td><td><asp:Label ID="lblMerchandise" runat="server" /></td></tr>
                <tr><td>Discount</td><td><asp:Label ID="lblDiscount" runat="server" /></td></tr>
                <tr><td>Shipping</td><td><asp:Label ID="lblShipping" runat="server" /></td></tr>
                <tr><td>Tax</td><td><asp:Label ID="lblTax" runat="server" /></td></tr>
                <tr class="grand"><td>Total</td><td><asp:Label ID="lblTotal" runat="server" /></td></tr>
            </table>
        </div>

        <p>
            <asp:Button ID="btnApprove" runat="server" Text="Approve" OnClick="btnApprove_Click" />
            <asp:Button ID="btnShip" runat="server" Text="Mark shipped" OnClick="btnShip_Click" />
            <asp:Button ID="btnCancel" runat="server" Text="Cancel order" OnClick="btnCancel_Click" />
        </p>
    </asp:Panel>
    <p><a href="Orders.aspx">Back to orders</a></p>
</asp:Content>
