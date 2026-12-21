using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Acme.OrderDesk.Business;

namespace Acme.OrderDesk.Business.Tests.Fakes
{
    /// <summary>What the outside was asked to do, in the order it was asked, across the fakes that share it.</summary>
    internal sealed class Journal
    {
        public readonly List<string> Entries = new List<string>();

        public void Add(string entry)
        {
            Entries.Add(entry);
        }
    }

    /// <summary>The seeded stock, which a test can move.</summary>
    internal sealed class StockInMemory : IStockCheck
    {
        private readonly Journal _journal;
        public readonly Dictionary<int, int> Units;

        public StockInMemory(Journal journal)
        {
            _journal = journal;
            Units = Seeded.Products().ToDictionary(p => p.Id, p => p.UnitsInStock);
        }

        public int UnitsInStock(int productId)
        {
            _journal.Add("stock " + productId);
            return Units[productId];
        }
    }

    /// <summary>Keeps the orders it is given; the next id is 8, as on the seeded database.</summary>
    internal sealed class NewOrdersInMemory : INewOrders
    {
        private readonly Journal _journal;
        public readonly List<NewOrder> Saved = new List<NewOrder>();
        private long _nextId = 8;

        public NewOrdersInMemory(Journal journal)
        {
            _journal = journal;
        }

        public long Save(NewOrder order)
        {
            _journal.Add("save " + order.OrderNumber);
            Saved.Add(order);
            return _nextId++;
        }
    }

    internal sealed class RecordingActivityLog : IActivityLog
    {
        private readonly Journal _journal;
        public readonly List<string> Lines = new List<string>();

        public RecordingActivityLog(Journal journal)
        {
            _journal = journal;
        }

        public void Info(string message)
        {
            _journal.Add("log");
            Lines.Add(message);
        }
    }

    /// <summary>Keeps the mail it is given, or throws <see cref="Failure"/> when one is set.</summary>
    internal sealed class RecordingMail : ICustomerMail
    {
        internal sealed class Mail
        {
            public string To;
            public string Subject;
            public string Body;
        }

        private readonly Journal _journal;
        public readonly List<Mail> Sent = new List<Mail>();
        public Exception Failure;

        public RecordingMail(Journal journal)
        {
            _journal = journal;
        }

        public void Send(string to, string subject, string htmlBody)
        {
            _journal.Add("mail " + to);
            if (Failure != null)
                throw Failure;
            Sent.Add(new Mail { To = to, Subject = subject, Body = htmlBody });
        }
    }

    /// <summary>
    /// Money and times as the site writes them under en-US: <c>Money.Format</c> and
    /// <c>TextUtil.Stamp</c> in Acme.Common, which use the current culture. The patterns are written
    /// out as .NET Framework 4.8 has them, because the platform's own en-US is not the same on
    /// .NET 10 (findings.md, Phase 1, 1.2): on Linux it puts a narrow no-break space before AM and
    /// PM. A .NET 10 host installs Acme.Common's LegacyCulture, which this project does not reference.
    /// </summary>
    internal sealed class SiteTextEnUs : IMoneyText, IStampText
    {
        private static readonly NumberFormatInfo Dollars = new NumberFormatInfo
        {
            CurrencySymbol = "$",
            CurrencyDecimalDigits = 2,
            CurrencyDecimalSeparator = ".",
            CurrencyGroupSeparator = ",",
            CurrencyGroupSizes = new[] { 3 },
            CurrencyPositivePattern = 0,    // $n
            CurrencyNegativePattern = 0,    // ($n)
        };

        public string Format(decimal amount)
        {
            return amount.ToString("C", Dollars);
        }

        public string Stamp(DateTime value)
        {
            // en-US "g": the short date, a space, the short time, a space, AM or PM.
            return value.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture);
        }
    }
}
