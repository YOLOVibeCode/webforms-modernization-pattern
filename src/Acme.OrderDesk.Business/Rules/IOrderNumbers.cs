using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-15: the number of a new order.</summary>
    public interface IOrderNumbers
    {
        string Next(DateTime placed);
    }
}
