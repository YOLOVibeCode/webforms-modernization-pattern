namespace Acme.OrderDesk.Business
{
    /// <summary>The highest sequence number among the order numbers that start with a prefix such as "SO-202612-"; 0 when there are none.</summary>
    public interface IOrderNumberSource
    {
        int HighestSequence(string prefix);
    }
}
