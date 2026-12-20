using System;
#if NETFRAMEWORK
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
#endif

namespace Acme.Common
{
    /// <summary>Deep copies of serializable objects (session carts, cached lookups).</summary>
    public static class ObjectCopier
    {
        /// <summary>Returns a deep copy of any [Serializable] object graph.</summary>
        public static T DeepClone<T>(T source)
        {
#if NETFRAMEWORK
            if (!typeof(T).IsSerializable)
                throw new ArgumentException("The type must be serializable.", "source");
            if (ReferenceEquals(source, null))
                return default(T);

            IFormatter formatter = new BinaryFormatter();
            using (MemoryStream stream = new MemoryStream())
            {
                formatter.Serialize(stream, source);
                stream.Seek(0, SeekOrigin.Begin);
                return (T)formatter.Deserialize(stream);
            }
#else
            // The same two answers first, so a caller meets the same refusals on both runtimes.
#pragma warning disable SYSLIB0050  // IsSerializable is marked obsolete along with BinaryFormatter; it still answers
            if (!typeof(T).IsSerializable)
#pragma warning restore SYSLIB0050
                throw new ArgumentException("The type must be serializable.", "source");
            if (ReferenceEquals(source, null))
                return default(T);

            // .NET 10 has no BinaryFormatter to copy with: the host makes the copy.
            IObjectCloner cloner = HostServices.ObjectCloner;
            if (cloner == null)
                throw new InvalidOperationException(
                    "ObjectCopier.DeepClone has nothing to copy with. On .NET 10 the host sets HostServices.ObjectCloner.");
            return cloner.DeepClone(source);
#endif
        }
    }
}
