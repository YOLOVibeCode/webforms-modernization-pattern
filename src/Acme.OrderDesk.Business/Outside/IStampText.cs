using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>A time written the way the site writes one.</summary>
    public interface IStampText
    {
        string Stamp(DateTime value);
    }
}
