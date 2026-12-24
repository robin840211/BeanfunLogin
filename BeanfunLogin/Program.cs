using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace BeanfunLogin
{
    static class Program
    {
        /// <summary>
        /// 應用程式的主要進入點。
        /// </summary>
        [STAThread]
        static void Main()
        {
#if EMBED_JSON
            AppDomain.CurrentDomain.AssemblyResolve += ResolveJson;
#endif
            Run();
        }

#if EMBED_JSON
        private static readonly Lazy<Assembly> JsonAssembly = new Lazy<Assembly>(() =>
        {
            using (var stream = typeof(Program).Assembly.GetManifestResourceStream("BeanfunLogin.Newtonsoft.Json.dll"))
            using (var reader = new BinaryReader(stream))
                return Assembly.Load(reader.ReadBytes((int)stream.Length));
        });

        private static Assembly ResolveJson(object sender, ResolveEventArgs args)
        {
            return new AssemblyName(args.Name).Name == "Newtonsoft.Json" ? JsonAssembly.Value : null;
        }
#endif

        // Register the resolver before the JIT loads the main form's dependencies.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Run()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            ServicePointManager.Expect100Continue = false;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                // Read one setting to load the settings file before the main form uses it.
                Properties.Settings.Default.loginGame.ToString();
                if (FixedPathSettingsProvider.WasReset)
                    MessageBox.Show("設定檔已損毀，已重置為預設值，程式將繼續執行。\n記住的帳號與選項需要重新設定。",
                        "BeanfunLogin", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                Application.Run(new main());
            }
            catch (Exception e) when (!System.Diagnostics.Debugger.IsAttached)
            {
                // Show startup failures instead of ending without a window.
                MessageBox.Show("程式發生未預期的錯誤，即將關閉。\n\n" + e,
                    "BeanfunLogin", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
