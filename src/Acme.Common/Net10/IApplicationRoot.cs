namespace Acme.Common
{
    /// <summary>
    /// The folder "~" stands for in a path such as "~/App_Data/logs". On .NET Framework the
    /// libraries ask System.Web. .NET 10 has no System.Web, so there the host answers through this.
    /// </summary>
    public interface IApplicationRoot
    {
        /// <summary>The physical folder of the application, for example the content root of a web site.</summary>
        string Path { get; }
    }
}
