using ClassLibrary.Common;
using ClassLibrary.Common.Omron;
using ClassLibrary.Helper;
using ClassLibrary.Model;
using ClassLibrary.PLC;
using ClassLibrary.PLC.Mitsubishi;
using ClassLibrary.PLC.Omron;
using Google.Protobuf.WellKnownTypes;
using Microsoft.VisualBasic.Devices;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Utilities.Net;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;

namespace ClassLibrary.Service
{
    public static class MMSCommunication
    {
        private static int NumberCheckNG = 1;
        private static int PortPlcOmron = 9600;
        private static string IpPlcOmron = "192.168.3.1";
        private static int NumberCatchOmron = 0;
        private static int NumberCatch = 0;
        private static int NumberErrorOmron = 0;
        private static int NumberError = 0;
        private static int NumberError1Omron = 0;
        private static int NumberError1 = 0;
        private static int NumberOk = 0;
        private static int NumberOkOmron = 0;
        private static int NumberOks = 0;
        private static int NumberOksOmron = 0;
        private static List<string> address = new List<string> { "9" };
        private static string fail = "";
        private static Random random = new Random();
        public static int syncInterval = 100;  //Thời gian lặp chu kỳ
        public static int thread_Id = 0; //Đặt Id cho thread để tạo thời gian sleep random

        public static int maxWrite = 5; // Số lần ghi PLC tối đa
        public static void ExecuteCommands()
        {
            try
            {
                IpPlcOmron = EditAppConfig.GetSetting("IpPlcOmron");
                PortPlcOmron = int.Parse(EditAppConfig.GetSetting("PortPlcOmron"));
                Thread thread = new Thread(new ThreadStart(delegate ()
                {
                    CreateRunThread1($@"192.168.3.1", thread_Id);
                }
                ));
                thread.Start();
                //Thread thread1 = new Thread(new ThreadStart(delegate ()
                //{
                //    thread_Id++;
                //    CreateRunThread($@"192.168.251.9", thread_Id);
                //}
                //));
                //thread1.Start();
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine($@"ExecuteCommands: {ex.Message}!");

            }

        }
        private static Task CreateRunThread(string address,int threadId)
        {
            McProtocolTcp mcProtocolTcp = new McProtocolTcp(address, 6009, McFrame.MC4E);
            Timer timerOmron = new Timer(10);
            timerOmron.Elapsed += async delegate (Object o, ElapsedEventArgs e)
            {
                //timerOmron.Stop();
                //try
                //{
                //    //OmronConnection omronConnection = new OmronConnection(address, 9600);
                //    //ReadMemoryCellPLC(omronConnection, address);
                //    //PLC_Communication pLC_Communication = new PLC_Communication();
                //    //ReadMemoryCellPLCKeyence(pLC_Communication, address);
                //    McProtocolTcp mcProtocolTcp = new McProtocolTcp(address, 6009, McFrame.MC4E);
                //    ReadMemoryCellPLCMitsu(mcProtocolTcp, address);
                //}
                //catch (Exception)
                //{
                //}
                //timerOmron.Start();
                timerOmron.Stop();
                //int divideDebug = (int)(syncInterval / thread_Id);
                //divideDebug = threadId * divideDebug;

                //// Sleep thread trong khoảng thời gian ngẫu nhiên để tránh toàn bộ các thread chạy đồng thời cùng lúc
                //Random rnd = new Random();
                //int rndSleep = rnd.Next(syncInterval - divideDebug) + (divideDebug);
                //Thread.Sleep(rndSleep);
                bool reConnect = false;
                if (!reConnect) // Nếu không mất kết nối
                {
                    reConnect = await TimerSyncData(mcProtocolTcp); // Đồng bộ dữ liệu
                    if (!reConnect)
                    {
                        using (Ping pingSender = new Ping())
                        {
                            PingReply reply = pingSender.Send(address);
                            if (reply.Status == IPStatus.Success) // Nếu ping được thì chạy lại Thread
                            {
                                await ReadMemoryCellPLCMitsu(mcProtocolTcp, address, threadId);
                            }
                        }
                    }
                    timerOmron.Start();
                }
            };
            timerOmron.Enabled = true;
            return null;
        }
        private static Task CreateRunThread1(string address, int threadId)
        {
            McProtocolTcp mcProtocolTcp = new McProtocolTcp(address, 6009, McFrame.MC4E);
            Timer timerOmron = new Timer(10);
            timerOmron.Elapsed += delegate (Object o, ElapsedEventArgs e)
            {
                timerOmron.Stop();
                try
                {
                    //Test("192.168.251.2");
                    OmronConnection omronConnection = new OmronConnection("192.168.3.101",address, 9600);
                    ReadMemoryCellPLC(omronConnection, address);
                }
                catch (Exception)
                {
                }
                timerOmron.Start();
            };
            timerOmron.Enabled = true;
            return null;
        }
        static async Task<bool> TimerSyncData(McProtocolTcp mcProtocolTcp)
        {
            bool reConnect = true;
            if (await mcProtocolTcp.Open() == 0)
            {
                reConnect = false;
            }
            return reConnect;
        }
        public static void ReadMemoryCellPLCKeyence(PLC_Communication Connection, string address)
        {
            try
            {
                while (!Connection.Connected)
                {
                    Connection.TcpConnect(address, 8501);
                }
                string data = HexStringToString( Connection.SendCommand("RDS DM12000.H 16").Replace("\r", "").Replace("\n", ""));
                TestWriteReadKeyence(Connection, address, 13000, data);

            }
            catch (Exception)
            {
            }
            finally
            {
                Connection.TcpClose();
            }
        }
        public static async Task<bool> ReadMemoryCellPLCMitsu(McProtocolTcp mcProtocolTcp, string address, int threadId)
        {
            try
            {
                string value = await mcProtocolTcp.ReadAndGetResult("D1400", 6, 2, 6); 
                List<int> listWrite = new List<int>();
                if (value.Length < 12) // Nếu giá trị cần ghi ngắn hơn 2 lần số thanh ghi thì thêm "_" cho đủ ký tự
                {
                    int fixValueLength = 12 - value.Length;
                    for (int f = 0; f < fixValueLength; f++)
                    {
                        value += "_";
                    }
                }
                else // Nếu không thì chỉ lấy đủ số ký tự cho ô nhớ cần ghi
                {
                    value = value.Substring(0, 12);
                }
                listWrite = StrToDec(value);
                // Chuyển giá trị ghi cho đúng định dạng int array
                int[] writeArr = listWrite.ToArray();
                // Ghi giá trị vào thanh ghi
                int result_WriteRecipe = await WriteMemoryAsync(mcProtocolTcp, "D1700", writeArr);
                // Doc lai gia tri de check
                string dataRegisterStr = await mcProtocolTcp.ReadAndGetResult("D1700", 6, 2, 6);

                if (dataRegisterStr.Equals(value)) //Nếu giá trị đọc được giống giá trị ghi tức là ghi thành công, thì thoát vòng lặp
                {
                    NumberOk++;
                    ColorConsole.WriteLine($@"Mitsu - IP: {address} - Write string: '{value}' - Read again: {dataRegisterStr}-> NumberCatch({NumberCatch})/NG({NumberError})/({NumberOks}/{NumberOk})");
                }
                else // Nếu không giống thì tiếp tục ghi lại
                {
                    NumberError++;
                    ColorConsole.Warn($@"Mitsu - IP: {address} - Write string: '{value}' - Read again: {dataRegisterStr}-> NumberCatch({NumberCatch})/NG({NumberError})/({NumberOks}/{NumberOk})");
                }
                if (NumberOk > 100000)
                {
                    NumberOks++;
                    NumberOk = 0;
                }
            }
            catch (Exception ex)
            {
                NumberCatch++;
                ColorConsole.Error($@"Mitsu - IP: {address} -> {ex.Message} - NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");
            }
            finally
            {
            }
            return false;
        }
        public static async Task<int> WriteMemoryAsync(McProtocolTcp mcProtocolTcp, string Register_Id, int[] value)
        {
            int result = 0;
            //McProtocolTcp mcProtocolTcp = new McProtocolTcp(inputData.Machine_IP, int.Parse(inputData.Machine_Port), McFrame.MC3E);
            if (await mcProtocolTcp.Open() == 0)
            {
                result = await mcProtocolTcp.WriteDeviceBlock(Register_Id, value);
                //mcProtocolTcp.Close();
            }
            return result;
        }
        public static List<int> StrToDec(string str)
        {
            // Dien dau "_" cho du ky tu
            // Tach thanh cap 2 ky tu
            // Chay duyet mang tren
            // Dao thu tu tung phan tu va chuyen ve dang thap phan ma ASCII
            // Ghi so thap phan vao thanh ghi tuong ung
            List<int> rs = new List<int>();
            List<string> strArr = ChunksUpto(str, 2).ToList();
            foreach (string str2 in strArr)
            {
                string str3 = Reverse(str2);
                var binaryString = ToBinary(ConvertToByteArray(str3, Encoding.ASCII));
                string decimalStr = Convert.ToInt32(binaryString, 2).ToString();
                rs.Add(Int32.Parse(decimalStr));
            }

            return rs;
        }
        public static string Reverse(string s)
        {
            char[] charArray = s.ToCharArray();
            Array.Reverse(charArray);
            return new string(charArray);
        }
        static IEnumerable<string> ChunksUpto(string str, int maxChunkSize)
        {
            for (int i = 0; i < str.Length; i += maxChunkSize)
            {
                //yield return str.Substring(i, Math.Min(maxChunkSize, str.Length - i));
                string val = str.Substring(i, Math.Min(maxChunkSize, str.Length - i));
                if (val.Length == 1) val += "_";
                yield return val;
            }
        }
        public static byte[] ConvertToByteArray(string str, Encoding encoding)
        {
            return encoding.GetBytes(str);
        }
        public static String ToBinary(Byte[] data)
        {
            return string.Join("", data.Select(byt => Convert.ToString(byt, 2).PadLeft(8, '0')));
        }
        public static void ReadMemoryCellPLC(OmronConnection omronConnection,string address)
        {
            try
            {
                //string dataWrite1 = omronConnection.ReadString("D", 800, 6);
                //TestWriteRead(omronConnection, address, 800, "1___________", "1");
                //TestWriteRead(omronConnection, address, 800, dataWrite1, "2");
                //string dataWrite1 = omronConnection.ReadString("D", 800, 16);
                //omronConnection.WriteString("D", 700, dataWrite1);
                //string reRead = omronConnection.ReadString("D", 700, 16);
                //if (!dataWrite1.Equals(reRead))
                //{
                //    NumberError++;
                //    ColorConsole.Warn($@"IP: {address} - Write string: '{dataWrite1}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/({NumberOks}/{NumberOk})");
                //}
                //else
                //{
                //    NumberOk++;
                //    ColorConsole.Info($@"IP: {address} - Write string: '{dataWrite1}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/({NumberOks}/{NumberOk})");
                //}
                //string dataWrite2 = omronConnection.ReadString("D", 817, 14);
                //omronConnection.WriteString("D", 717, dataWrite2);
                //reRead = omronConnection.ReadString("D", 717, 14);
                //if (!dataWrite2.Equals(reRead))
                //{
                //    NumberError++;
                //    ColorConsole.Warn($@"Omron: {address} - Write string: '{dataWrite2}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");
                //}
                //else
                //{
                //    NumberOk++;
                //    ColorConsole.Info($@"Omron: {address} - Write string: '{dataWrite2}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");
                //}
                string reRead = "";
                string dataWrite3 = omronConnection.ReadInt("D", 450, 1);
                omronConnection.WriteInt("D", 500, dataWrite3);
                reRead = omronConnection.ReadInt("D", 500, 1);
                if (!dataWrite3.Equals(reRead))
                {
                    NumberError++;
                    ColorConsole.Warn($@"Omron: {address} - Write Int: '{dataWrite3}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");
                }
                else
                {
                    NumberOk++;
                    ColorConsole.Info($@"Omron: {address} - Write Int: '{dataWrite3}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");
                }
                string dataWrite4 = omronConnection.ReadFloat("D", 600, 5);
                omronConnection.WriteFloat("D", 500, dataWrite4);
                reRead = omronConnection.ReadFloat("D", 500, 5);
                if (!dataWrite4.Equals(reRead))
                {
                    NumberError++;
                    ColorConsole.Warn($@"Omron: {address} - Write Float: '{dataWrite4}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");
                }
                else
                {
                    NumberOk++;
                    ColorConsole.Info($@"Omron: {address} - Write Float: '{dataWrite4}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/OK({NumberOks}/{NumberOk})");

                }
                if (NumberOk > 100000)
                {
                    NumberOks++;
                    NumberOk = 0;
                }
            }
            catch (Exception)
            {

            }
            finally
            {
                omronConnection?.Close();
            }
        }
        private static string CreateDataCheck(int NumberRegiter, int Value)
        {
            List<string> list = new List<string>();
            for (int i = 0; i < NumberRegiter; i++)
            {
                list.Add(Value.ToString());
                Value++;
            }
            return String.Join(" ", list.ToArray());
        }
        private static string RandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length).Select(s => s[random.Next(s.Length)]).ToArray());
        }
        private static void TestWriteRead(OmronConnection omronConnection, string address, int StartRegiter,string value, string TypeError = "1" )
        {
            try
            {
                omronConnection.WriteString("D", (StartRegiter - 100), value);
                string reRead = omronConnection.ReadString("D", (StartRegiter - 100), 6);
                if (!value.Equals(reRead))
                {
                    if (TypeError == "2")
                    {
                        NumberError1Omron++;
                    }
                    else
                    {
                        NumberErrorOmron++;
                    }
                    ColorConsole.Warn($@"Omron({address}) - Write string: '{value}' - Read again: {reRead}-> NumberCatch({NumberCatchOmron})//NG({NumberError1Omron})/({NumberOksOmron}/{NumberOkOmron})");
                }
                else
                {
                    NumberOkOmron++;
                    //ColorConsole.WriteLine($@"Omron({address}) - Write string: '{value}' - Read again: {reRead}-> NumberCatch({NumberCatchOmron})/NG({NumberError1Omron})/({NumberOksOmron}/{NumberOkOmron})");

                }
                if (NumberOkOmron > 100000)
                {
                    NumberOksOmron++;
                    NumberOkOmron = 0;
                }
            }
            catch (Exception ex)
            {
                NumberCatchOmron++;
                ColorConsole.Error($@"Omron({address}): {ex.Message} - NumberCatch({NumberCatchOmron})/NG({NumberError1Omron})/NG1({NumberError1Omron})/OK({NumberOksOmron}/{NumberOkOmron})");
            }
        }
        private static void Test(string address)
        {
            bool connect = false;
            UdpClient udpClient_nx102 = new UdpClient();
            try
            {
                udpClient_nx102.Client.SendTimeout = 3000;
                udpClient_nx102.Client.ReceiveTimeout = 3000;
                udpClient_nx102.Connect(address, 9600);
                connect = true;
                Test test = new Test(udpClient_nx102, connect);
                string D0 = test.ReadFromDPLC(udpClient_nx102, 198, 2, 800, 12);
                bool k = test.WriteByteToDPLC(udpClient_nx102, 198, 2, 700, D0);
                string D1 = test.ReadFromDPLC(udpClient_nx102, 198, 2, 700, 12);
                if (D0 == D1 && k)
                {
                    NumberOkOmron++;
                    ColorConsole.Info($@"OMRON: {address} - Write String: '{D0}' - Read again: {D1}-> NumberCatch({NumberCatchOmron})/NG({NumberErrorOmron})/OK({NumberOksOmron}/{NumberOkOmron})");
                }
                else
                {
                    NumberErrorOmron++;
                    ColorConsole.Warn($@"OMRON: {address} - Write String: '{D0}' - Read again: {D1}-> NumberCatch({NumberCatchOmron})/NG({NumberErrorOmron})/OK({NumberOksOmron}/{NumberOkOmron})");
                }
            }
            catch
            {
                NumberCatchOmron++;
                connect = false;
            }
            finally
            {
                if (connect)
                {
                    udpClient_nx102?.Close();
                }
            }
        }
        private static void TestWriteReadKeyence(PLC_Communication Connection, string address, int StartRegiter, string value)
        {
            try
            {
                Connection.SendCommand($@"WRS DM{StartRegiter}.H 16 " + HexStringToWritePLC(value, 16));
                string reRead = HexStringToString(Connection.SendCommand($@"RDS DM{StartRegiter}.H 16").Replace("\r", "").Replace("\n", ""));
                if (!value.Equals(reRead))
                {
                    NumberError++;
                    ColorConsole.Warn($@"IP: {address} - Write string: '{value}' - Read again: {reRead}-> NumberCatch({NumberCatch})/NG({NumberError})/({NumberOks}/{NumberOk})");
                }
                else
                {
                    NumberOk++;
                }
                if (NumberOk > 100000)
                {
                    NumberOks++;
                    NumberOk = 0;
                }
            }
            catch (Exception ex)
            {
                NumberCatch++;
                ColorConsole.Error($@"ReadMemoryCellPLC({address}): {ex.Message} - NumberCatch({NumberCatch})/NG({NumberError})/NG1({NumberError1})/OK({NumberOks}/{NumberOk})");
            }
        }
        private static string HexStringToWritePLC(string str, int registerNum)
        {
            /**
             * Author: Thanh Trung
             * Change String to Hex String for Write to PLC Command
            */
            string hexStrReturn = "";
            try
            {
                if (str.Length < registerNum * 2)
                {
                    int addStrNum = registerNum * 2 - str.Length;
                    for (int i = 0; i < addStrNum; i++)
                    {
                        str += " ";
                    }
                }
                for (int i = 0; i < registerNum; i++)
                {
                    string hexStr = StringToHexString(str.Substring(i * 2, 2));
                    hexStrReturn += " " + hexStr;
                }
                hexStrReturn = hexStrReturn.Substring(1);
            }
            catch (Exception )
            {
                //avoidMultiSameMessBox("HexStringToWritePLC: " + ex.Message);
            }
            return hexStrReturn;
        }
        private static string HexStringToString(string hexString)
        {
            string Result = "";
            try
            {
                string[] intArray = hexString.Split(' ').ToArray();
                ushort[] u = new ushort[(intArray.Length-1)*2];
                for (int i = 0; i < intArray.Length-1; i++)
                {
                    Result += (char)Convert.ToUInt16(intArray[i].Substring(0, 2), 16);
                    Result += (char)Convert.ToUInt16(intArray[i].Substring(2,2), 16);
                }
            }
            catch (Exception)
            {

            }
            return Result;
        }
        private static string StringToHexString(string str)
        {
            /**
             * Author: DaTdP
             * Convert string to hex string
            */
            var sb = new StringBuilder();
            try
            {
                var bytes = Encoding.Unicode.GetBytes(str);
                foreach (var t in bytes)
                {
                    if (t != 0) sb.Append(t.ToString("X2"));
                }
            }
            catch (Exception)
            {
                //avoidMultiSameMessBox("StringToHexString: " + ex.Message);
            }
            return sb.ToString(); // return: "48656C6C6F20776F726C64" for "Hello world"
        }
    }
}
       

