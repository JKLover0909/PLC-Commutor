using System.Configuration;

namespace ClassLibrary.Common
{
    public class EditAppConfig
    {
        /// <summary>
        /// Author: DaTdP<br/>
        /// Document update: 2023-08-05<br/>
        /// Get setting in app.config<br/>
        /// </summary>
        ///
        /// <param name="key">key in appSettings</param>
        ///
        /// <code>
        /// <configuration>
        ///     ...
        ///     <appSettings>
        ///         <add key="ShowConsole" value="true" />
        ///     <appSettings>
        ///     ...
        /// <configuration/>
        /// </code>

        public static string GetSetting(string _key)
        {
            string val = ConfigurationManager.AppSettings[_key] ?? "==============No config==============";
            if (ConfigurationManager.AppSettings[_key] == "==============No config==============")
            {
                ColorConsole.Warn($@"Không đọc được {_key} trong app.config");
                val = "";
            }
            return val;
        }

        /// <summary>
        /// Author: DaTdP<br/>
        /// Document update: 2023-08-05<br/>
        /// Set setting in app.config<br/>
        /// <code>
        ///     Line<br/>
        /// </code>
        /// </summary>
        ///
        /// <param name="key">key in appSettings</param>
        /// <param name="value">value in appSettings</param>
        ///
        /// <code>
        /// <configuration>
        ///     ...
        ///     <appSettings>
        ///         <add key="ShowConsole" value="true" />
        ///     <appSettings>
        ///     ...
        /// <configuration/>
        /// </code>
        ///
        private static void SetSetting(string key, string value)
        {
            Configuration configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
            configuration.AppSettings.Settings[key].Value = value;
            configuration.Save(ConfigurationSaveMode.Full, true);
            ConfigurationManager.RefreshSection("appSettings");
        }

    }
}
