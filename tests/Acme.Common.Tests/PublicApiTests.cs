using System;
using System.IO;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// The assembly's identity and public surface. PublicApi.net48.txt was recorded from the build
    /// the legacy site uses; PublicApi.net10.0.txt is what the .NET 10 build offers. A change to
    /// either file is a change other applications can see, and comparing the two shows what an
    /// application gains or loses when it moves.
    /// </summary>
    public class PublicApiTests
    {
#if NETFRAMEWORK
        private const string Target = "net48";
#else
        private const string Target = "net10.0";
#endif

        [Fact]
        public void The_assembly_identity_and_public_members_are_the_recorded_ones()
        {
            string recorded = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "PublicApi." + Target + ".txt")).Replace("\r\n", "\n");

            Recorded.Equal(recorded, ApiListing.Describe(typeof(Money).Assembly), "PublicApi.Acme.Common." + Target + ".txt");
        }
    }
}
