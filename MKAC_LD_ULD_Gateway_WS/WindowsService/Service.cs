using ClassLibrary;
using ClassLibrary.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

namespace WindowsService
{
    public partial class Service : ServiceBase
    {
        public Service()
        {
            InitializeComponent();
        }

        protected override void OnStart(string[] args)
        {
            StartService("Service");
        }

        protected override void OnStop()
        {
        }

        internal void StartService(string _RunAs)
        {
            ColorConsole.WriteLine($@"======================= Run as {_RunAs.ToUpper()} =======================");
            MainCore MainStart = new MainCore();
            MainStart.Main();
        }
    }
}
