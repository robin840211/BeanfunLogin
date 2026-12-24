using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace BeanfunLogin
{
    // Keeps every user setting in one file at a fixed location:
    //   %LOCALAPPDATA%\BeanfunLogin\settings.xml
    // The default .NET provider uses a path that contains a hash of the
    // executable location and the assembly version, so settings were lost
    // whenever the program was updated or moved, and a damaged file stopped
    // the program from starting.
    internal sealed class FixedPathSettingsProvider : SettingsProvider
    {
        private static readonly string BaseDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeanfunLogin");

        public static readonly string DirectoryPath = BaseDirectory;
        public static readonly string FilePath = Path.Combine(BaseDirectory, "settings.xml");
        public static readonly string DamagedFilePath = FilePath + ".bad";

        // True when a damaged settings file was set aside during this run.
        public static bool WasReset { get; private set; }

        private const string MutexName = @"Local\BeanfunLogin.Settings";
        private static readonly object Sync = new object();
        private static Dictionary<string, string> values;

        // Changes that a failed save could not write; the next save retries them.
        private static readonly Dictionary<string, string> Pending = new Dictionary<string, string>();

        // Set when the file exists but could not be opened. Nothing is
        // written in that case, so an intact file is never replaced by defaults.
        private static bool fileUnavailable;

        // True when the settings file could not be read, so the values in
        // use are defaults rather than what the file holds.
        public static bool FileUnavailable { get { return fileUnavailable; } }

        public override string ApplicationName
        {
            get { return "BeanfunLogin"; }
            set { }
        }

        public override void Initialize(string name, NameValueCollection config)
        {
            base.Initialize("FixedPathSettingsProvider", config);
        }

        public override SettingsPropertyValueCollection GetPropertyValues(SettingsContext context, SettingsPropertyCollection collection)
        {
            var result = new SettingsPropertyValueCollection();
            lock (Sync)
            {
                EnsureLoaded();

                foreach (SettingsProperty property in collection)
                {
                    var value = new SettingsPropertyValue(property);
                    string stored;
                    // A missing or unreadable value falls back to the default.
                    if (values.TryGetValue(property.Name, out stored))
                        value.SerializedValue = stored;
                    value.IsDirty = false;
                    result.Add(value);
                }
            }
            return result;
        }

        public override void SetPropertyValues(SettingsContext context, SettingsPropertyValueCollection collection)
        {
            lock (Sync)
            {
                EnsureLoaded();
                if (fileUnavailable)
                    return;

                foreach (SettingsPropertyValue value in collection)
                {
                    // SerializedValue is null for a setting still at its default.
                    if (value.IsDirty && value.SerializedValue != null)
                        Pending[value.Name] = Convert.ToString(value.SerializedValue);
                }
                if (Pending.Count == 0)
                    return;

                WithFileLock(() =>
                {
                    // Another running copy may have saved since this one loaded:
                    // start from the file and apply only what changed here.
                    Dictionary<string, string> merged = TryRead() ?? new Dictionary<string, string>(values);
                    foreach (KeyValuePair<string, string> change in Pending)
                        merged[change.Key] = change.Value;
                    if (Write(merged))
                    {
                        values = merged;
                        Pending.Clear();
                    }
                    return merged;
                });
            }
        }

        private static void EnsureLoaded()
        {
            if (values != null)
                return;

            values = WithFileLock(Load);
            if (values == null)
            {
                // Another copy held the file for too long: run on defaults
                // and leave the file alone.
                fileUnavailable = true;
                values = new Dictionary<string, string>();
            }
        }

        // Serializes file access between running copies of the program.
        // Returns null without running the action when the lock is not obtained.
        private static Dictionary<string, string> WithFileLock(Func<Dictionary<string, string>> action)
        {
            using (var mutex = new Mutex(false, MutexName))
            {
                bool owned = false;
                try
                {
                    try { owned = mutex.WaitOne(3000); }
                    catch (AbandonedMutexException) { owned = true; }
                    if (!owned)
                    {
                        Debug.WriteLine("settings file is busy in another copy");
                        return null;
                    }
                    return action();
                }
                finally
                {
                    if (owned)
                        mutex.ReleaseMutex();
                }
            }
        }

        private static Dictionary<string, string> Load()
        {
            if (!File.Exists(FilePath))
                return ImportLegacy();

            // A file that is locked or not accessible is not damaged: retry
            // briefly, then run on defaults without touching it.
            for (int attempt = 0; ; ++attempt)
            {
                try
                {
                    return Read(FilePath);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    if (attempt < 4)
                    {
                        Thread.Sleep(200);
                        continue;
                    }
                    Debug.WriteLine("settings file is not accessible: " + e.Message);
                    fileUnavailable = true;
                    return new Dictionary<string, string>();
                }
                catch (Exception e)
                {
                    Debug.WriteLine("settings file is damaged: " + e.Message);
                    WasReset = true;
                    SetAsideDamagedFile();
                    // Start a new file so the next run does not import earlier settings.
                    var empty = new Dictionary<string, string>();
                    Write(empty);
                    return empty;
                }
            }
        }

        private static Dictionary<string, string> Read(string path)
        {
            var result = new Dictionary<string, string>();
            XElement root = XDocument.Load(path, LoadOptions.PreserveWhitespace).Root;
            if (root == null || root.Name != "settings")
                throw new XmlException("unexpected root element");
            foreach (XElement setting in root.Elements("setting"))
            {
                string name = (string)setting.Attribute("name");
                if (name != null)
                    result[name] = setting.Value;
            }
            return result;
        }

        private static Dictionary<string, string> TryRead()
        {
            try
            {
                return File.Exists(FilePath) ? Read(FilePath) : null;
            }
            catch (Exception e)
            {
                Debug.WriteLine("could not re-read settings: " + e.Message);
                return null;
            }
        }

        // Keep the damaged file for inspection, or delete it when that fails,
        // so the next start does not report the same problem again.
        private static void SetAsideDamagedFile()
        {
            try
            {
                File.Delete(DamagedFilePath);
                File.Move(FilePath, DamagedFilePath);
            }
            catch (Exception e)
            {
                Debug.WriteLine("could not keep the damaged settings file: " + e.Message);
                try { File.Delete(FilePath); }
                catch (Exception) { }
            }
        }

        // First run with the fixed path: take over the settings the default
        // provider saved. Files saved for this executable location come first,
        // then every other one, newest first; unreadable files are skipped.
        private static Dictionary<string, string> ImportLegacy()
        {
            try
            {
                if (!Directory.Exists(BaseDirectory))
                    return new Dictionary<string, string>();

                string ownFolder = null;
                try
                {
                    // ...\BeanfunLogin.exe_Url_<hash>\<version>\user.config
                    string ownFile = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
                    ownFolder = Path.GetDirectoryName(Path.GetDirectoryName(ownFile));
                }
                catch (Exception e)
                {
                    Debug.WriteLine("could not locate earlier settings of this copy: " + e.Message);
                }

                IEnumerable<string> candidates = Directory.GetFiles(BaseDirectory, "user.config", SearchOption.AllDirectories)
                    .OrderByDescending(path => ownFolder != null && path.StartsWith(ownFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(File.GetLastWriteTimeUtc);

                foreach (string candidate in candidates)
                {
                    try
                    {
                        var imported = new Dictionary<string, string>();
                        foreach (XElement setting in XDocument.Load(candidate, LoadOptions.PreserveWhitespace)
                            .Descendants("BeanfunLogin.Properties.Settings").Elements("setting"))
                        {
                            string name = (string)setting.Attribute("name");
                            XElement value = setting.Element("value");
                            if (name != null && value != null)
                                imported[name] = value.Value;
                        }
                        if (imported.Count == 0)
                            continue;

                        // Save at once so the import happens only one time.
                        Write(imported);
                        return imported;
                    }
                    catch (Exception e)
                    {
                        Debug.WriteLine("skipped unreadable earlier settings: " + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine("could not import earlier settings: " + e.Message);
            }
            return new Dictionary<string, string>();
        }

        // Write to a temporary file first so that an interrupted save cannot
        // leave a half-written settings file behind.
        private static bool Write(Dictionary<string, string> current)
        {
            try
            {
                Directory.CreateDirectory(BaseDirectory);
                var document = new XDocument(new XElement("settings",
                    current.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                        .Select(pair => new XElement("setting", new XAttribute("name", pair.Key), pair.Value))));

                string temporary = FilePath + ".tmp";
                document.Save(temporary);
                if (File.Exists(FilePath))
                    File.Replace(temporary, FilePath, null);
                else
                    File.Move(temporary, FilePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.WriteLine("could not save settings: " + e.Message);
                return false;
            }
        }
    }
}
