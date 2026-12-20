using System.Configuration;
using System.Globalization;

namespace Acme.Common
{
    /// <summary>Typed access to the appSettings section of the application's config file.</summary>
    public static class AppConfig
    {
        public static string Get(string key, string defaultValue)
        {
            string value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? defaultValue : value;
        }

        public static int GetInt(string key, int defaultValue)
        {
            int result;
            return int.TryParse(ConfigurationManager.AppSettings[key], out result) ? result : defaultValue;
        }

        public static bool GetBool(string key, bool defaultValue)
        {
            bool result;
            return bool.TryParse(ConfigurationManager.AppSettings[key], out result) ? result : defaultValue;
        }

        public static decimal GetDecimal(string key, decimal defaultValue)
        {
            decimal result;
            return decimal.TryParse(ConfigurationManager.AppSettings[key], NumberStyles.Number, CultureInfo.InvariantCulture, out result)
                ? result
                : defaultValue;
        }
    }
}
