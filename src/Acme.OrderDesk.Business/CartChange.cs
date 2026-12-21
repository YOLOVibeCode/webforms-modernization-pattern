namespace Acme.OrderDesk.Business
{
    /// <summary>What adding a line came to: a new cart, or the reason it was refused and the cart left as it was.</summary>
    public sealed class CartChange
    {
        private CartChange(Cart cart, string error)
        {
            Cart = cart;
            Error = error;
        }

        /// <summary>The cart with the line added; null when the line was refused.</summary>
        public Cart Cart { get; private set; }

        /// <summary>Why the line was refused; null when it was added.</summary>
        public string Error { get; private set; }

        public static CartChange Done(Cart cart)
        {
            return new CartChange(cart, null);
        }

        public static CartChange Refused(string error)
        {
            return new CartChange(null, error);
        }
    }
}
