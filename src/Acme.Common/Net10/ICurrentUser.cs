namespace Acme.Common
{
    /// <summary>
    /// Who a log line is written for. On .NET Framework the log asks System.Web for the "Role"
    /// value of the session. .NET 10 has no System.Web, so there the host answers through this.
    /// </summary>
    public interface ICurrentUser
    {
        /// <summary>The name to write, or null when nobody is signed in.</summary>
        string Name { get; }
    }
}
