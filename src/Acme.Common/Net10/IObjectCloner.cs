namespace Acme.Common
{
    /// <summary>
    /// Makes a deep copy of an object. On .NET Framework ObjectCopier does that with
    /// BinaryFormatter. .NET 10 has no BinaryFormatter, so there the host makes the copy and
    /// hands it over through this.
    /// </summary>
    public interface IObjectCloner
    {
        /// <summary>
        /// A copy that shares nothing with <paramref name="source"/>. ObjectCopier never passes null
        /// and never passes a type that is not marked serializable.
        /// </summary>
        T DeepClone<T>(T source);
    }
}
