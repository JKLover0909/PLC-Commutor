using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Model
{
    public class SendMMSApiInput
    {
        public string Machine_Id { get; set; }
        public string Command_Type { get; set; }
        public string Data_String { get; set; }
        public List<SendDataObj> Data_Array { get; set; }
    }

    public class SendDataObj
    {
        public SendDataObj(string Data_Field, string Value)
        {
            this.Data_Field = Data_Field;
            this.Value = Value;
        }
        public string Value { get; set; }
        public string Data_Field { get; set; }
    }
}
