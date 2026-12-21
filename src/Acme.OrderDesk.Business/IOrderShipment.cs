namespace Acme.OrderDesk.Business
{
    /// <summary>DETAIL-4.</summary>
    public interface IOrderShipment
    {
        OrderActionResult Ship(int orderId);
    }
}
