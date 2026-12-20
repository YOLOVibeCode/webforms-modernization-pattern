<%@ Page Title="New order" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="OrderEntry.aspx.cs" Inherits="Acme.OrderDesk.Web.OrderEntry" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>New order</h1>
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />

    <asp:Panel ID="pnlEntry" runat="server">
        <fieldset>
            <legend>Customer</legend>
            <asp:DropDownList ID="ddlCustomer" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlCustomer_SelectedIndexChanged" />
            <asp:Label ID="lblCustomerInfo" runat="server" CssClass="hint" />
        </fieldset>

        <fieldset>
            <legend>Lines</legend>
            <asp:DropDownList ID="ddlProduct" runat="server" />
            Qty
            <asp:TextBox ID="txtQuantity" runat="server" Width="50" Text="1" />
            <asp:Button ID="btnAdd" runat="server" Text="Add line" OnClick="btnAdd_Click" />
            <asp:GridView ID="gvCart" runat="server" AutoGenerateColumns="false" CssClass="grid" OnRowCommand="gvCart_RowCommand" EmptyDataText="No lines yet.">
                <Columns>
                    <asp:BoundField DataField="Sku" HeaderText="SKU" />
                    <asp:BoundField DataField="Name" HeaderText="Item" />
                    <asp:BoundField DataField="Quantity" HeaderText="Qty" />
                    <asp:BoundField DataField="UnitPrice" HeaderText="Unit price" DataFormatString="{0:C}" />
                    <asp:BoundField DataField="DiscountPct" HeaderText="Qty break %" />
                    <asp:BoundField DataField="LineTotal" HeaderText="Line total" DataFormatString="{0:C}" />
                    <asp:ButtonField CommandName="RemoveLine" Text="Remove" />
                </Columns>
            </asp:GridView>
            <asp:Label ID="lblWeight" runat="server" CssClass="hint" />
        </fieldset>

        <fieldset>
            <legend>Shipping and promo</legend>
            Ship to
            <asp:DropDownList ID="ddlShipState" runat="server" />
            <asp:CheckBox ID="chkRush" runat="server" Text="Rush (+$15.00)" />
            Promo code
            <asp:TextBox ID="txtPromo" runat="server" Width="100" />
            <br />
            Notes<br />
            <asp:TextBox ID="txtNotes" runat="server" TextMode="MultiLine" Rows="3" Columns="60" />
        </fieldset>

        <asp:Button ID="btnCalculate" runat="server" Text="Calculate" OnClick="btnCalculate_Click" />
        <asp:Button ID="btnSubmit" runat="server" Text="Submit order" OnClick="btnSubmit_Click" />
    </asp:Panel>

    <asp:Panel ID="pnlTotals" runat="server" CssClass="totals" Visible="false">
        <h2>Totals</h2>
        <table>
            <tr><td>Merchandise</td><td><asp:Label ID="lblMerchandise" runat="server" /></td></tr>
            <tr><td>Discount</td><td><asp:Label ID="lblDiscount" runat="server" /></td></tr>
            <tr><td>Shipping</td><td><asp:Label ID="lblShipping" runat="server" /></td></tr>
            <tr><td>Tax</td><td><asp:Label ID="lblTax" runat="server" /></td></tr>
            <tr class="grand"><td>Total</td><td><asp:Label ID="lblTotal" runat="server" /></td></tr>
        </table>
        <asp:Label ID="lblPromoMessage" runat="server" CssClass="hint" /><br />
        <asp:Label ID="lblShipDate" runat="server" CssClass="hint" /><br />
        <asp:Label ID="lblCredit" runat="server" CssClass="warning" />
    </asp:Panel>

    <asp:Panel ID="pnlConfirmation" runat="server" CssClass="confirmation" Visible="false">
        <asp:Label ID="lblConfirmation" runat="server" />
        <asp:HyperLink ID="lnkOrder" runat="server" Text="View the order" />
        | <a href="OrderEntry.aspx">Enter another order</a>
    </asp:Panel>
</asp:Content>
