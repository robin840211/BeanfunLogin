using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace BeanfunLogin
{
    // The two DPAPI encrypted credential files, kept next to settings.xml.
    internal static class CredentialFiles
    {
        // The remembered password.
        public static readonly string UserStatePath = Path.Combine(FixedPathSettingsProvider.DirectoryPath, "UserState.dat");
        // The saved account list.
        public static readonly string UserListPath = Path.Combine(FixedPathSettingsProvider.DirectoryPath, "UserList.dat");

        // Earlier versions kept the file in the working directory. Take it over
        // only when it can be decrypted with the current entropy; otherwise
        // leave it untouched.
        public static void Migrate(string path, string entropy)
        {
            try
            {
                string oldPath = Path.GetFileName(path);
                if (File.Exists(path) || !File.Exists(oldPath))
                    return;

                ProtectedData.Unprotect(File.ReadAllBytes(oldPath), Encoding.UTF8.GetBytes(entropy), DataProtectionScope.CurrentUser);
                Directory.CreateDirectory(FixedPathSettingsProvider.DirectoryPath);
                try
                {
                    File.Move(oldPath, path);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    File.Copy(oldPath, path);
                }
            }
            catch (Exception e)
            {
                Debug.WriteLine("could not migrate " + path + ": " + e.Message);
            }
        }

        // Removes a file that could not be decrypted. A file is kept when the
        // failure may be temporary: it could not be read, or the settings that
        // hold its entropy are unavailable.
        public static void DeleteUndecryptable(string path, Exception reason)
        {
            if (!(reason is CryptographicException) || FixedPathSettingsProvider.FileUnavailable)
                return;
            try { File.Delete(path); }
            catch (Exception e) { Debug.WriteLine("could not delete " + path + ": " + e.Message); }
        }

        // Deletes the file, and the one an earlier version left in the working directory.
        public static void Delete(string path)
        {
            // The "do not remember" option in use may only be a default while
            // the settings file is unavailable; keep the stored credentials.
            if (FixedPathSettingsProvider.FileUnavailable)
                return;
            if (File.Exists(path))
                File.Delete(path);
            string oldPath = Path.GetFileName(path);
            if (File.Exists(oldPath))
                File.Delete(oldPath);
        }

        // Writes to a temporary file first, so a failed write keeps the old file.
        public static void Write(string path, byte[] data)
        {
            // Without the settings file the entropy cannot be saved and the
            // options in use are defaults; leave the stored credentials alone.
            if (FixedPathSettingsProvider.FileUnavailable)
                throw new IOException("設定檔目前無法讀取，請重新啟動程式後再試。");
            Directory.CreateDirectory(FixedPathSettingsProvider.DirectoryPath);
            // Unique names, so two running copies never share a temporary file.
            string unique = "." + Guid.NewGuid().ToString("N");
            string tempPath = path + unique + ".tmp";
            try
            {
                File.WriteAllBytes(tempPath, data);
                if (File.Exists(path))
                {
                    string backupPath = path + unique + ".bak";
                    try
                    {
                        File.Replace(tempPath, path, backupPath);
                    }
                    catch
                    {
                        // A failed replace can leave the old file under the backup name.
                        if (!File.Exists(path) && File.Exists(backupPath))
                            File.Move(backupPath, path);
                        throw;
                    }
                    try { File.Delete(backupPath); }
                    catch (Exception e) { Debug.WriteLine("could not delete " + backupPath + ": " + e.Message); }
                }
                else
                    File.Move(tempPath, path);
            }
            finally
            {
                // Already gone after a successful write.
                try { File.Delete(tempPath); }
                catch (Exception e) { Debug.WriteLine("could not delete " + tempPath + ": " + e.Message); }
            }
        }
    }
}
