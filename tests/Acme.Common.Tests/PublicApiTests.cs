using System;
using System.IO;
using Acme.Testing;
using Xunit;

namespace Acme.Common.Tests
{
    /// <summary>
    /// The assembly's identity and public surface, recorded from the build the legacy site uses.
    /// A change to PublicApi.net48.txt is a change other applications can see.
    /// </summary>
    public class PublicApiTests
    {
        [Fact]
        public void The_assembly_identity_and_public_members_are_the_recorded_ones()
        {
            string recorded = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "PublicApi.net48.txt")).Replace("\r\n", "\n");

            Recorded.Equal(recorded, ApiListing.Describe(typeof(Money).Assembly), "PublicApi.Acme.Common.net48.txt");
        }
    }
}
