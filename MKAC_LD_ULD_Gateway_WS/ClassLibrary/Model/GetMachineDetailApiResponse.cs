using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Model
{
    public class GetMachineDetailApiResponse
    {
        public int code { get; set; }
        public string message { get; set; }
        public MachineDetail[] data { get; set; }
    }

    public class MachineDetail
    {
        public string Gateway_Id { get; set; }
        public string Machine_Id { get; set; }
        public string Machine_Name { get; set; }
        public string Ip { get; set; }
        public string Port { get; set; }
        public string Machine_Type_Id { get; set; }
        public string Command_Id { get; set; }
        public string Command { get; set; }
        public string Command_Type { get; set; }
        public string Value_Number { get; set; }
        public string Value_Type { get; set; }
        public string Data_Field { get; set; }
    }
}
