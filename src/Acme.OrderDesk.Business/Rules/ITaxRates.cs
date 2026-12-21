namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// ENTRY-11 up to the rounding: the sales tax rate of the ship-to state and the amount it applies
    /// to. Rounding the tax is not here: the two copies of the pricing round differently.
    /// </summary>
    public interface ITaxRates
    {
        /// <summary>The rate in percent.</summary>
        decimal Rate(string state);

        decimal Taxable(string state, decimal net, decimal safety, decimal shipping);
    }
}
