namespace Acme.Common
{
    /// <summary>
    /// Where a .NET 10 host hands the libraries the two things System.Web used to tell them.
    /// Set once, at start-up. A member left null means "not a web application": the libraries
    /// then use the account the program runs as and the folder it runs from, exactly as they do
    /// on .NET Framework outside a web request.
    /// </summary>
    public static class HostServices
    {
        private static volatile ICurrentUser _currentUser;
        private static volatile IApplicationRoot _applicationRoot;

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
    }
}
