using System;
using System.Collections.Generic;
using System.Configuration;

namespace Acme.Testing
{
    /// <summary>
    /// Changes appSettings values in memory for one test and puts the old values back afterwards.
    /// A null value stands for a key that is not in the configuration file.
    /// </summary>
    internal sealed class AppSettingScope : IDisposable
    {
        private readonly Dictionary<string, string> _before = new Dictionary<string, string>();

        public AppSettingScope Set(string key, string value)
        {
            if (!_before.ContainsKey(key))
                _before[key] = ConfigurationManager.AppSettings[key];
            ConfigurationManager.AppSettings.Set(key, value);
            return this;
        }

        public void Dispose()
        {
            foreach (KeyValuePair<string, string> setting in _before)
                ConfigurationManager.AppSettings.Set(setting.Key, setting.Value);
        }
    }
}
