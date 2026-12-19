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
            // Default value of SecurityProtocol are SSL3.0 and TLS1.0
            // Beanfun requires TLS1.2 after Sep 19 2019
            // Set SecurityProtocol to SSL3.0 and TLS1.2
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new main());
        }
    }
}
