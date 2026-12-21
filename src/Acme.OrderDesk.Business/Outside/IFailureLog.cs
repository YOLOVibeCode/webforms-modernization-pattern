using System;

namespace Acme.OrderDesk.Business
{
    /// <summary>Records a failure the user was told about, with the exception behind it.</summary>
    public interface IFailureLog
    {
        void Error(string message, Exception ex);
    }
}
