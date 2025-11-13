using ClassLibrary.Common;
using ClassLibrary.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Helper
{
    public class SortDataByKey
    {
        public static List<List<MachineDetail>> ByMachine_Id(MachineDetail[] dataObjects)
        {
            try
            {
                Array.Sort(dataObjects, delegate (MachineDetail x, MachineDetail y)
                {
                    return x.Machine_Id.CompareTo(y.Machine_Id);
                });
                List<List<MachineDetail>> result = new List<List<MachineDetail>>();

                List<MachineDetail> list = new List<MachineDetail>();

                string previousMachine = null;

                foreach (MachineDetail dataObject in dataObjects)
                {
                    if (previousMachine != dataObject.Machine_Id) // forming lists of commands belonging to each machine
                    {
                        previousMachine = dataObject.Machine_Id;
                        if (list.Count != 0)
                        {
                            List<MachineDetail> clone = new List<MachineDetail>(list);

                            list.Clear();

                            result.Add(clone);
                        }

                        list.Add(dataObject);
                    }
                    else
                    {
                        list.Add(dataObject);
                    }
                }

                if (list.Count != 0) // dealing with the last list that can't be dealt with in the above foreach loop
                {
                    result.Add(list);
                }

                return result;
            }
            catch (Exception ex)
            {
                ColorConsole.Error(ex.Message);
                return null;
            }
        }
    }
}
