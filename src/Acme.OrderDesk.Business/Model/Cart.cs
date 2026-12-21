using System;
using System.Collections.Generic;

namespace Acme.OrderDesk.Business
{
    /// <summary>
    /// The order being entered, kept in the session between postbacks. The sums over its lines
    /// moved here from <c>OrderEntry.BindCart</c>, <c>btnCalculate_Click</c> and <c>btnSubmit_Click</c>,
    /// which summed the lines the same way.
    /// </summary>
    [Serializable]
    public sealed class Cart
    {
        private readonly List<CartLine> _lines = new List<CartLine>();

        /// <summary>The lines in the order they were added.</summary>
        public IList<CartLine> Lines
        {
            get { return _lines; }
        }

        public int Count
        {
            get { return _lines.Count; }
        }

        /// <summary>A cart with copies of these lines, to change without changing this one.</summary>
        public Cart Copy()
        {
            var copy = new Cart();
            foreach (CartLine line in _lines)
                copy._lines.Add(line.Copy());
            return copy;
        }

        /// <summary>The sum of the line totals.</summary>
        public decimal Merchandise
        {
            get
            {
                decimal merchandise = 0;
                foreach (CartLine line in _lines)
                    merchandise += line.LineTotal;
                return merchandise;
            }
        }

        /// <summary>The sum of the line totals of clearance items, which never get a discount.</summary>
        public decimal Clearance
        {
            get
            {
                decimal clearance = 0;
                foreach (CartLine line in _lines)
                    if (line.Category == "CLEARANCE") clearance += line.LineTotal;
                return clearance;
            }
        }

        /// <summary>The sum of the line totals of safety gear, which Texas and Florida do not tax.</summary>
        public decimal Safety
        {
            get
            {
                decimal safety = 0;
                foreach (CartLine line in _lines)
                    if (line.Category == "SAFETY") safety += line.LineTotal;
                return safety;
            }
        }

        /// <summary>
        /// ENTRY-7: the shipping weight, the sum of quantity times unit weight, added up in binary
        /// floating point as it always was (see findings: 90 units of 1.1 lb weigh 99.00000000000001 lb).
        /// </summary>
        public double Weight
        {
            get
            {
                double weight = 0;
                foreach (CartLine line in _lines)
                    weight += line.Quantity * line.WeightLbs;
                return weight;
            }
        }
    }
}
