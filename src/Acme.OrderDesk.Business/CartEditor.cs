using System.Globalization;

namespace Acme.OrderDesk.Business
{
    /// <summary>Moved from <c>OrderEntry.btnAdd_Click</c> and <c>gvCart_RowCommand</c>.</summary>
    public sealed class CartEditor : ICartEditor
    {
        private readonly IProductLookup _products;
        private readonly IQuantityBreaks _breaks;
        private readonly ISiteCulture _culture;

        public CartEditor(IProductLookup products, IQuantityBreaks breaks, ISiteCulture culture)
        {
            _products = products;
            _breaks = breaks;
            _culture = culture;
        }

        public CartChange Add(Cart cart, string productId, string quantity)
        {
            if (productId == "")
                return CartChange.Refused("Select a product.");
            int count;
            if (!int.TryParse(quantity.Trim(), NumberStyles.Integer, _culture.Culture, out count) || count < 1)
                return CartChange.Refused("Quantity must be a whole number of 1 or more.");

            Product product = _products.Find(int.Parse(productId, NumberStyles.Integer, _culture.Culture));

            // work on a copy so a rejected line never leaves a half-edited cart in the session
            Cart copy = cart.Copy();

            CartLine line = null;
            foreach (CartLine existing in copy.Lines)
            {
                if (existing.ProductId == product.Id)
                    line = existing;
            }

            int newQuantity = count + (line == null ? 0 : line.Quantity);
            if (newQuantity > 999)
                return CartChange.Refused("No more than 999 of one item per order. Call the warehouse for pallet quantities.");
            if (newQuantity > product.UnitsInStock)
                return CartChange.Refused("Only " + product.UnitsInStock + " of " + product.Sku + " in stock.");

            if (line == null)
            {
                if (copy.Count >= 8)
                    return CartChange.Refused("An order can have at most 8 lines.");
                line = new CartLine();
                line.ProductId = product.Id;
                line.Sku = product.Sku;
                line.Name = product.Name;
                line.Category = product.Category;
                line.UnitPrice = product.UnitPrice;
                line.WeightLbs = product.WeightLbs;
                copy.Lines.Add(line);
            }
            line.Quantity = newQuantity;

            PricedLine priced = _breaks.Price(line.Category, newQuantity, line.UnitPrice);
            line.DiscountPct = priced.DiscountPct;
            line.LineTotal = priced.LineTotal;
            return CartChange.Done(copy);
        }

        public Cart Remove(Cart cart, int lineIndex)
        {
            if (lineIndex >= 0 && lineIndex < cart.Count)
                cart.Lines.RemoveAt(lineIndex);
            return cart;
        }
    }
}
