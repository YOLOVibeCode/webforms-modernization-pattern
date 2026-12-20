using System;
using System.Collections.Generic;
using System.Data;
using System.Runtime.Serialization;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// On .NET Framework ObjectCopier copies with BinaryFormatter, and the first five tests say what
    /// such a copy is like. .NET 10 has no BinaryFormatter. There the host makes the copy
    /// (IObjectCloner, an approved difference: docs/modernization/behavior-changes.md, 2), and the
    /// tests say what ObjectCopier still decides itself and what it hands to the host.
    /// </summary>
    public class ObjectCopierTests
    {
        [Serializable]
        private sealed class Basket
        {
            public string Customer;
            public List<Line> Lines = new List<Line>();
            [NonSerialized] public string Scratch;
        }

        [Serializable]
        private sealed class Line
        {
            public string Sku;
            public int Quantity;
            public decimal Price;
            public Basket Owner;
        }

        private sealed class NotSerializable
        {
            public int Value = 1;
        }

        [Serializable]
        private sealed class Wrapper
        {
            public object Inside;
        }

        private static Basket NewBasket()
        {
            Basket basket = new Basket { Customer = "Baker & Sons Hardware", Scratch = "not copied" };
            basket.Lines.Add(new Line { Sku = "HW-1001", Quantity = 20, Price = 12.50m, Owner = basket });
            basket.Lines.Add(new Line { Sku = "SF-3001", Quantity = 2, Price = 18.00m, Owner = basket });
            return basket;
        }

#if !NETFRAMEWORK
        // A cloner a host could supply for the one thing the site copies: the cart, a DataTable.
        private sealed class TableCloner : IObjectCloner
        {
            public T DeepClone<T>(T source)
            {
                object boxed = source;
                DataTable table = boxed as DataTable;
                if (table == null) throw new NotSupportedException("This host copies data tables only.");
                return (T)(object)table.Copy();
            }
        }

        // Remembers what it was asked to copy, and hands back what the test told it to.
        private sealed class Asked : IObjectCloner
        {
            public readonly List<object> Sources = new List<object>();
            public object Answer;

            public T DeepClone<T>(T source)
            {
                Sources.Add(source);
                return (T)Answer;
            }
        }

        // Installs a cloner the way a host does at start-up, for one test.
        private sealed class Host : IDisposable
        {
            private readonly IObjectCloner _saved = HostServices.ObjectCloner;

            public Host(IObjectCloner cloner)
            {
                HostServices.ObjectCloner = cloner;
            }

            public void Dispose()
            {
                HostServices.ObjectCloner = _saved;
            }
        }
#endif

#if NETFRAMEWORK
        [Fact]
        public void DeepClone_copies_the_whole_object_graph()
        {
            Basket original = NewBasket();

            Basket copy = ObjectCopier.DeepClone(original);

            Assert.NotSame(original, copy);
            Assert.NotSame(original.Lines, copy.Lines);
            Assert.NotSame(original.Lines[0], copy.Lines[0]);
            Assert.Equal("Baker & Sons Hardware", copy.Customer);
            Assert.Equal(2, copy.Lines.Count);
            Assert.Equal("HW-1001", copy.Lines[0].Sku);
            Assert.Equal(20, copy.Lines[0].Quantity);
            Assert.Equal(12.50m, copy.Lines[0].Price);
            Assert.Equal("SF-3001", copy.Lines[1].Sku);
        }

        [Fact]
        public void A_change_to_the_copy_does_not_reach_the_original()
        {
            Basket original = NewBasket();

            Basket copy = ObjectCopier.DeepClone(original);
            copy.Lines[0].Quantity = 99;
            copy.Lines.RemoveAt(1);

            Assert.Equal(20, original.Lines[0].Quantity);
            Assert.Equal(2, original.Lines.Count);
        }

        [Fact]
        public void References_inside_the_graph_point_into_the_copy()
        {
            Basket copy = ObjectCopier.DeepClone(NewBasket());

            Assert.Same(copy, copy.Lines[0].Owner);
            Assert.Same(copy, copy.Lines[1].Owner);
        }

        [Fact]
        public void Fields_marked_NonSerialized_are_left_out()
        {
            Assert.Null(ObjectCopier.DeepClone(NewBasket()).Scratch);
        }

        [Fact]
        public void Simple_values_come_back_equal()
        {
            Assert.Equal(42, ObjectCopier.DeepClone(42));
            Assert.Equal(12.50m, ObjectCopier.DeepClone(12.50m));
            Assert.Equal("text", ObjectCopier.DeepClone("text"));
            Assert.Equal(new DateTime(2026, 12, 21, 13, 5, 0), ObjectCopier.DeepClone(new DateTime(2026, 12, 21, 13, 5, 0)));
        }
#else
        [Fact]
        public void On_NET_10_the_copy_is_the_one_the_host_makes()
        {
            Basket original = NewBasket(), made = NewBasket();
            Asked host = new Asked { Answer = made };

            using (new Host(host))
                Assert.Same(made, ObjectCopier.DeepClone(original));

            Assert.Same(original, Assert.Single(host.Sources));
        }

        [Fact]
        public void On_NET_10_without_a_cloner_from_the_host_DeepClone_says_what_is_missing()
        {
            using (new Host(null))
            {
                InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => ObjectCopier.DeepClone(NewBasket()));

                Assert.Equal("ObjectCopier.DeepClone has nothing to copy with. On .NET 10 the host sets HostServices.ObjectCloner.", error.Message);
            }
        }

        [Fact]
        public void On_NET_10_the_host_is_not_asked_about_null_or_about_a_type_that_is_not_serializable()
        {
            Asked host = new Asked();

            using (new Host(host))
            {
                Assert.Null(ObjectCopier.DeepClone<Basket>(null));
                Assert.Throws<ArgumentException>(() => ObjectCopier.DeepClone(new NotSerializable()));
            }

            Assert.Empty(host.Sources);
        }
#endif

        [Fact]
        public void Null_comes_back_as_null()
        {
            Assert.Null(ObjectCopier.DeepClone<Basket>(null));
            Assert.Null(ObjectCopier.DeepClone<string>(null));
        }

        [Fact]
        public void A_type_that_is_not_serializable_is_refused()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => ObjectCopier.DeepClone(new NotSerializable()));

            Assert.Equal("source", error.ParamName);
            Assert.StartsWith("The type must be serializable.", error.Message);
        }

        [Fact]
        public void The_check_looks_at_the_declared_type_not_at_the_object()
        {
            IList<int> numbers = new List<int> { 1, 2, 3 };

            // List<int> is serializable, but the interface it is declared as is not
            Assert.Throws<ArgumentException>(() => ObjectCopier.DeepClone(numbers));

            // and a serializable wrapper gets past the check with something inside that is not
            Wrapper wrapper = new Wrapper { Inside = new NotSerializable() };
#if NETFRAMEWORK
            Assert.Throws<SerializationException>(() => ObjectCopier.DeepClone(wrapper));
#else
            // on .NET 10 it gets past the check just the same, and what becomes of it is the host's business
            Asked host = new Asked { Answer = wrapper };
            using (new Host(host))
                ObjectCopier.DeepClone(wrapper);
            Assert.Same(wrapper, Assert.Single(host.Sources));
#endif
        }

        // What the order entry page does with the cart it keeps in the session.
        [Fact]
        public void A_DataTable_is_copied_with_its_columns_rows_and_row_states()
        {
            DataTable cart = new DataTable("Cart");
            cart.Columns.Add("ProductId", typeof(int));
            cart.Columns.Add("Sku", typeof(string));
            cart.Columns.Add("Quantity", typeof(int));
            cart.Columns.Add("UnitPrice", typeof(decimal));
            cart.Columns.Add("Weight", typeof(double));
            cart.Rows.Add(1, "HW-1001", 20, 12.50m, 4.2);
            cart.AcceptChanges();
            cart.Rows.Add(7, "HW-1003", 3, 4.25m, 0.1);

#if !NETFRAMEWORK
            // On .NET 10 the copy is the host's. For a DataTable, DataTable.Copy() is all a host needs.
            using (new Host(new TableCloner()))
#endif
            {
                DataTable copy = ObjectCopier.DeepClone(cart);
                copy.Rows[0]["Quantity"] = 99;

                Assert.NotSame(cart, copy);
                Assert.Equal("Cart", copy.TableName);
                Assert.Equal(5, copy.Columns.Count);
                Assert.Equal(typeof(decimal), copy.Columns["UnitPrice"].DataType);
                Assert.Equal(typeof(double), copy.Columns["Weight"].DataType);
                Assert.Equal(2, copy.Rows.Count);
                Assert.Equal(7, copy.Rows[1]["ProductId"]);
                Assert.Equal(4.25m, copy.Rows[1]["UnitPrice"]);
                Assert.Equal(0.1, copy.Rows[1]["Weight"]);
                Assert.Equal(DataRowState.Added, copy.Rows[1].RowState);
                Assert.Equal(DataRowState.Modified, copy.Rows[0].RowState);
                Assert.Equal(20, cart.Rows[0]["Quantity"]);
                Assert.Equal(DataRowState.Unchanged, cart.Rows[0].RowState);
            }
        }
    }
}
