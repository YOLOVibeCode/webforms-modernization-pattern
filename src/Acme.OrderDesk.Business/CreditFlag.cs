namespace Acme.OrderDesk.Business
{
    /// <summary>DASH-4: how close a customer is to the credit limit. The page words it.</summary>
    public enum CreditFlag
    {
        None,

        /// <summary>80% of the limit or more.</summary>
        NearLimit,

        /// <summary>More than 100% of the limit.</summary>
        OverLimit,
    }
}
