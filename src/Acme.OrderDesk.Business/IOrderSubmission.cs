namespace Acme.OrderDesk.Business
{
    /// <summary>ENTRY-14 and ENTRY-16: saving an order and telling the customer.</summary>
    public interface IOrderSubmission
    {
        SubmitResult Submit(OrderDraft draft);
    }
}
