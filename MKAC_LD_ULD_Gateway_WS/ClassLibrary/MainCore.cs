using ClassLibrary.Common;
using ClassLibrary.Helper;
using ClassLibrary.Model;
using ClassLibrary.Service;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.ComTypes;
using System.Timers;

namespace ClassLibrary
{
    public class MainCore
    {
        public void Main()
        {
            try
            {
                string apiAddressGet = EditAppConfig.GetSetting("getAddress");
                string Token = EditAppConfig.GetSetting("Token");
                GetMachineDetailApiInput getMachineDetailApiInput = new GetMachineDetailApiInput
                {
                    ActionName = EditAppConfig.GetSetting("ActionName"),
                    ServiceName = EditAppConfig.GetSetting("ServiceName"),
                    Condition = new ConditionObject()
                };
                MMSCommunication.ExecuteCommands();
            }
            catch (Exception ex)
            {
                ColorConsole.Error("\n" + ex.ToString());
            }
        }
    }
}
