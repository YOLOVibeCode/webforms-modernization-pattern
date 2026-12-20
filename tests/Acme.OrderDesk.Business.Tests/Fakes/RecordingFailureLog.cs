using System;
using System.Collections.Generic;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>Keeps the failures written to it.</summary>
    internal sealed class RecordingFailureLog : IFailureLog
    {
        public readonly List<KeyValuePair<string, Exception>> Errors = new List<KeyValuePair<string, Exception>>();

        public void Error(string message, Exception ex)
        {
            Errors.Add(new KeyValuePair<string, Exception>(message, ex));
        }
    }
}
