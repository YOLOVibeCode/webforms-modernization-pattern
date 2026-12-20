namespace Acme.Common
{
    /// <summary>
    /// Where a .NET 10 host hands the libraries what .NET Framework itself used to give them.
    /// Set once, at start-up.
    /// <para>
    /// CurrentUser and ApplicationRoot stand in for System.Web. Left null they mean "not a web
    /// application": the libraries then use the account the program runs as and the folder it runs
    /// from, exactly as they do on .NET Framework outside a web request.
    /// </para>
    /// <para>
    /// ObjectCloner stands in for BinaryFormatter. Left null, ObjectCopier.DeepClone cannot copy
    /// and says so.
    /// </para>
    /// </summary>
    public static class HostServices
    {
        private static volatile ICurrentUser _currentUser;
        private static volatile IApplicationRoot _applicationRoot;
        private static volatile IObjectCloner _objectCloner;

        /// <summary>Who log lines are written for.</summary>
        public static ICurrentUser CurrentUser
        {
            get { return _currentUser; }
            set { _currentUser = value; }
        }

        /// <summary>The folder "~" stands for.</summary>
        public static IApplicationRoot ApplicationRoot
        {
            get { return _applicationRoot; }
            set { _applicationRoot = value; }
        }

        /// <summary>What ObjectCopier.DeepClone copies with.</summary>
        public static IObjectCloner ObjectCloner
        {
            get { return _objectCloner; }
            set { _objectCloner = value; }
        }
    }
}
