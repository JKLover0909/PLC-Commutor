
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

using ClassLibrary;
using ClassLibrary.Common;

namespace WindowsService
{

    internal static class Program
    {
        /// <summary>
        /// Author: DaTdP<br/>
        /// Document update: 2023-08-05<br/>
        /// Define service info
        /// </summary>
        public static string App_Description = "[MKAC] Get data from MKAC Load/Unload to send to MMS Service";
        public static string API_ServiceName = "[MKAC] Load Unload Gateway WS";

        public static string PORT = "";
        private const int MF_BYCOMMAND = 0x00000000;
        public const int SC_CLOSE = 0xF060;

        [DllImport("user32.dll")]
        public static extern int DeleteMenu(IntPtr hMenu, int nPosition, int wFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GetConsoleWindow();

        /// <summary>
        /// Author: DaTdP<br/>
        /// Document update: 2023-08-05<br/>
        /// Main start program<br/>
        /// </summary>
        ///
        /// <param name="args">Argument in call *.exe</param>
        public static void Main(string[] args)
        {
            // disable Close button
            DeleteMenu(GetSystemMenu(GetConsoleWindow(), false), SC_CLOSE, MF_BYCOMMAND);

            System.IO.Directory.SetCurrentDirectory(System.AppDomain.CurrentDomain.BaseDirectory); // Gán path thư mục app thực thế vào CurrentDirectory. Nếu không gán sẽ tự lấy thư mục C:\Windows\System32

            if (args.FirstOrDefault()?.ToUpper() == "/CONSOLE" || EditAppConfig.GetSetting("ShowConsole").ToUpper() == "TRUE")
                RunAsConsole();
            else
                RunAsService();
        }

        private static void RunAsConsole()
        {
            Service service = new Service();
            service.StartService("Service");
            Console.ReadKey();
            service.Stop();
        }

        private static void RunAsService()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new Service()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}
