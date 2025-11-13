using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ClassLibrary.Helper;
using ClassLibrary.Common.Omron;
using Google.Protobuf.WellKnownTypes;
using System.Text.RegularExpressions;
using ClassLibrary.Common;
using MySqlX.XDevAPI.Common;
using Newtonsoft.Json.Linq;
using ClassLibrary.PLC.Mitsubishi;
using Org.BouncyCastle.Utilities;
using System.Xml.Linq;
using System.Runtime.Remoting.Contexts;
using Org.BouncyCastle.Utilities.Net;
using IPAddress = System.Net.IPAddress;

namespace ClassLibrary.PLC.Omron
{
    public class OmronConnection
    {
        private UdpClient udpClient_nx102 = new UdpClient();
        private string ip;
        private string PCip;
        private int port;
        private int Timeout = 3000;
        private byte[] Address = new byte[2];
        private IPEndPoint RemoteIpEndPoint_read_bytes = new IPEndPoint(IPAddress.Any, 9600);
        private bool Connected
        {
            get
            {
                if (udpClient_nx102 == null)
                    return false;
                else
                    return udpClient_nx102.Client.Connected;
            }
        }
        public OmronConnection(string PCip, string ip, int port)
        {
            this.PCip = PCip;
            this.ip = ip;
            this.port = port;
            string[] ipPLC = PCip.Split('.');
            string[] ipPC = ip.Split('.');
            Address[1] = BitConverter.GetBytes(int.Parse(ipPLC.Last()))[0];
            Address[0] = BitConverter.GetBytes(int.Parse(ipPC.Last()))[0];
            udpClient_nx102.Client.SendTimeout = Timeout;
            udpClient_nx102.Client.ReceiveTimeout = Timeout;
            udpClient_nx102.Connect(ip, port);
        }
        public void Close()
        {
            if (udpClient_nx102 !=null && udpClient_nx102.Client.Connected)
            {
                udpClient_nx102.Client.Close();
            }
        }
        public bool WriteString(string memoryAreaType, int dmnum, string value)
        {
            if (value.Length % 2 == 1) value += "\0";
            int NumberRegiter = (int)(value.Length / 2);
            byte[] ByteArray = new byte[1024];
            byte[] myByte = new byte[1024];
            List<byte> Commandlist = new List<byte>();
            bool writeSuccess = false;
            byte[] CommandExp = new byte[]
            {
                0x80, 0x00, 0x02, 0x00, 0x96,
                0x00, 0x00, 0xC0, 0x00, 0x00,
                0x01, 0x02, 0x82, 0x1B, 0x58,
                0x00, 0x00, 0x01,
                0x00,0x01
            };
            try
            {
                CommandExp[4] = Address[0];
                CommandExp[7] = Address[1];
                switch (memoryAreaType)
                {
                    case "D":
                    case "DM":
                        CommandExp[12] = 0x82;
                        break;
                    case "CIO":
                        CommandExp[12] = 0xB0;
                        break;
                    case "W":
                        CommandExp[12] = 0xB1;
                        break;
                    case "H":
                        CommandExp[12] = 0xB2;
                        break;
                }
                CommandExp[13] = (byte)(dmnum >> 8);
                CommandExp[14] = (byte)(dmnum & 0xff);
                CommandExp[15] = 0x00;
                CommandExp[16] = (byte)(NumberRegiter >> 8);
                CommandExp[17] = (byte)(NumberRegiter & 0xff);
                Commandlist.AddRange(CommandExp);

                for (int i = 0; i < NumberRegiter; i++)
                {
                    string part = value.Substring(i * 2, 2);
                    byte[] bytes = System.Text.Encoding.ASCII.GetBytes(part);
                    ushort result = BitConverter.ToUInt16(bytes, 0);
                    if (i == 0)
                    {
                        Commandlist[Commandlist.Count - 2] = (byte)(result >> 8);
                        Commandlist[Commandlist.Count - 1] = (byte)(result & 0xff);
                    }
                    else
                    {
                        Commandlist.Add((byte)(result >> 8));
                        Commandlist.Add((byte)(result & 0xff));
                    }
                }
                ByteArray = Commandlist.ToArray();
                if (Connected)
                {
                    udpClient_nx102.Send(ByteArray, ByteArray.Length);
                    myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                    writeSuccess = WriteDM_Received_Data(myByte);
                }
            }
            catch (Exception)
            {
                writeSuccess = false;
            }
            while (!writeSuccess)
            {
                try
                {
                    if (Connected)
                    {
                        udpClient_nx102.Send(ByteArray, ByteArray.Length);
                        myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                        writeSuccess = WriteDM_Received_Data(myByte);
                    }
                }
                catch (Exception)
                {
                    writeSuccess = false;
                }
            }
            return writeSuccess;
        }
        public string ReadString(string memoryAreaType, int dmnum, int qnt = 1)
        {
            qnt++;//Có 1 bit cuối cùng mặc đinh là null nên phải đọc thêm 1 ô nhớ nữa để xử lý
            string ICF = "80", RSV = "00", GTC = "02", DNA = "00", DA1 = "00", DA2 = "00", SNA = "00", SA1 = "0A", SA2 = "00", SID = "AA";
            int X, Cnt = 0;
            List<byte> ByteList = new List<byte>();
            byte[] ByteArray = new byte[1024];
            byte[] myByte = new byte[1024];
            string Header, tmp1, CMND, Result;
            try
            {
                string[] D_parts = ip.Split('.');
                int D_fin = Convert.ToInt16(D_parts[3]);
                DA1 = D_fin.ToString("x2").ToUpper();
                Header = ICF + RSV + GTC + DNA + DA1 + DA2 + SNA + SA1 + SA2 + SID;
                string cmd_write = "0101";
                string cmd_area;
                switch (memoryAreaType)
                {
                    case "D":
                    case "DM":
                        cmd_area = "82";
                        break;
                    case "CIO":
                        cmd_area = "B0";
                        break;
                    case "W":
                        cmd_area = "B1";
                        break;
                    case "H":
                        cmd_area = "B2";
                        break;
                    default:
                        cmd_area = "82";
                        break;
                }
                string cmd_startaddress = dmnum.ToString("x4");
                string cmd_byteempty = "00";
                string cmd_wordnumber = qnt.ToString("x4");
                CMND = Header + cmd_write + cmd_area + cmd_startaddress + cmd_byteempty + cmd_wordnumber;
                for (X = 0; X < CMND.Length; X += 2)
                {
                    tmp1 = CMND.Substring(X, 2);
                    ByteList.Add(Convert.ToByte(tmp1, 16));
                    //ByteArray[Cnt] = Convert.ToByte(tmp1, 16);
                    Cnt += 1;
                }
                ByteArray = ByteList.ToArray();
                ByteArray[4] = Address[0];
                ByteArray[7] = Address[1];
                if (Connected)
                {
                    udpClient_nx102.Send(ByteArray, ByteArray.Length);
                    IPEndPoint RemoteIpEndPoint_read_bytes = new IPEndPoint(IPAddress.Any, 9600);
                    myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                }
                byte[] bytes = new byte[qnt * 2];
                Array.Copy(myByte, 14, bytes, 0, qnt * 2);
                Result = Encoding.ASCII.GetString(ReverseBitsInArray(bytes));
                string a = Result.Substring(0, 1);
                if (Result.Length != qnt * 2 || Result.Substring(0, 1).Equals("\0")) Result = "";
            }
            catch (Exception ex)
            {
                ColorConsole.Error(ex.Message);
                Result = "";//Có lỗi cho đọc lại
            }
            while (String.IsNullOrEmpty(Result) || Result.Length != qnt * 2)
            {
                try
                {
                    if (Connected)
                    {
                        udpClient_nx102.Send(ByteArray, ByteArray.Length);
                        myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                    }
                    byte[] bytes = new byte[qnt * 2];
                    Array.Copy(myByte, 14, bytes, 0, qnt * 2);
                    Result = Encoding.ASCII.GetString(ReverseBitsInArray(bytes));
                    if (Result.Length != qnt * 2) Result = "";
                }
                catch (Exception)
                {
                    Result = "";
                }
            }
            return Result.Substring(0, (qnt - 1) * 2);
        }
        public bool WriteInt(string memoryAreaType, int dmnum, string value)
        {
            Thread.Sleep(10);
            int[] intArray = value.Split(' ').Select(int.Parse).ToArray();
            byte[] ByteArray = new byte[1024];
            byte[] myByte = new byte[1024];
            List<byte> Commandlist = new List<byte>();
            bool writeSuccess = false;
            byte[] CommandExp = new byte[]
            {
                0x80, 0x00, 0x02, 0x00, 0x96,
                0x00, 0x00, 0xC0, 0x00, 0x00,
                0x01, 0x02, 0x82, 0x1B, 0x58,
                0x00, 0x00, 0x01,
                0x00,0x01
            };
            try
            {
                CommandExp[4] = Address[0];
                CommandExp[7] = Address[1];
                switch (memoryAreaType)
                {
                    case "D":
                    case "DM":
                        CommandExp[12] = 0x82;
                        break;
                    case "CIO":
                        CommandExp[12] = 0xB0;
                        break;
                    case "W":
                        CommandExp[12] = 0xB1;
                        break;
                    case "H":
                        CommandExp[12] = 0xB2;
                        break;
                }
                CommandExp[13] = (byte)(dmnum >> 8);
                CommandExp[14] = (byte)(dmnum & 0xff);
                CommandExp[15] = 0x00;
                CommandExp[16] = (byte)(intArray.Length >> 8);
                CommandExp[17] = (byte)(intArray.Length & 0xff);
                Commandlist.AddRange(CommandExp);
                for (int i = 0; i < intArray.Length; i++)
                {
                    if (i == 0)
                    {
                        Commandlist[Commandlist.Count - 2] = (byte)(intArray[i] >> 8);
                        Commandlist[Commandlist.Count - 1] = (byte)(intArray[i] & 0xff);
                    }
                    else
                    {
                        Commandlist.Add((byte)(intArray[i] >> 8));
                        Commandlist.Add((byte)(intArray[i] & 0xff));
                    }
                }
                ByteArray = Commandlist.ToArray();
                if (Connected)
                {
                    udpClient_nx102.Send(ByteArray, ByteArray.Length);
                    myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                    writeSuccess = WriteDM_Received_Data(myByte);
                }
            }
            catch (Exception)
            {
                writeSuccess = false;
            }
            while (!writeSuccess)
            {
                try
                {
                    if (Connected)
                    {
                        udpClient_nx102.Send(ByteArray, ByteArray.Length);
                        myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                        writeSuccess = WriteDM_Received_Data(myByte);
                    }
                }
                catch (Exception)
                {
                    writeSuccess = false;
                }
            }
            return writeSuccess;
        }
        public string ReadInt(string memoryAreaType, int dmnum, int qnt = 1)
        {
            Thread.Sleep(10);
            string ICF = "80", RSV = "00", GTC = "02", DNA = "00", DA1 = "00", DA2 = "00", SNA = "00", SA1 = "0A", SA2 = "00", SID = "AA";
            int X, Cnt = 0;
            byte[] ByteArray = new byte[1024];
            byte[] myByte = new byte[1024];
            string Header, tmp1, CMND, Result = "";
            try
            {
                string[] D_parts = ip.Split('.');
                int D_fin = Convert.ToInt16(D_parts[3]);
                DA1 = D_fin.ToString("x2").ToUpper();
                Header = ICF + RSV + GTC + DNA + DA1 + DA2 + SNA + SA1 + SA2 + SID;
                string cmd_write = "0101";
                string cmd_area;
                switch (memoryAreaType)
                {
                    case "D":
                    case "DM":
                        cmd_area = "82";
                        break;
                    case "CIO":
                        cmd_area = "B0";
                        break;
                    case "W":
                        cmd_area = "B1";
                        break;
                    case "H":
                        cmd_area = "B2";
                        break;
                    default:
                        cmd_area = "82";
                        break;
                }
                string cmd_startaddress = dmnum.ToString("x4");
                string cmd_byteempty = "00";
                string cmd_wordnumber = qnt.ToString("x4");
                CMND = Header + cmd_write + cmd_area + cmd_startaddress + cmd_byteempty + cmd_wordnumber;
                ByteArray = new byte[CMND.Length / 2];
                for (X = 0; X < CMND.Length; X += 2)
                {
                    tmp1 = CMND.Substring(X, 2);
                    ByteArray[Cnt] = Convert.ToByte(tmp1, 16);
                    Cnt += 1;
                }
                ByteArray[4] = Address[0];
                ByteArray[7] = Address[1];
                if (Connected)
                {
                    udpClient_nx102.Send(ByteArray, ByteArray.Length);
                    myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                    Result = ReadDM_Received_Data(myByte, myByte.Length);
                    if (Result.Split(' ').Length != qnt) Result = "";//đọc loạn ô nhớ nên cần xem số lượng dữ liệu trả về có bằng số ô nhớ ở lệnh đọc không?
                }
            }
            catch (Exception)
            {
                Result = "";//Có lỗi cho đọc lại
            }
            while (String.IsNullOrEmpty(Result))
            {
                try
                {
                    if (Connected)
                    {
                        udpClient_nx102.Send(ByteArray, ByteArray.Length);
                        myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                        Result = ReadDM_Received_Data(myByte, myByte.Length);
                        if (Result.Split(' ').Length != qnt) Result = "";//đọc loạn ô nhớ nên cần xem số lượng dữ liệu trả về có bằng số ô nhớ ở lệnh đọc không?
                    }
                }
                catch (Exception)
                {
                    Result = "";
                }
            }
            return Result;
        }
        public string ReadFloat(string memoryAreaType, int dmnum, int qnt = 1)
        {
            int NumberRegiterRead = qnt * 2;
            string ICF = "80", RSV = "00", GTC = "02", DNA = "00", DA1 = "00", DA2 = "00", SNA = "00", SA1 = "0A", SA2 = "00", SID = "AA";
            int X, Cnt = 0;
            byte[] ByteArray = new byte[1024];
            byte[] myByte = new byte[1024];
            string Header, tmp1, CMND, Result = "";
            try
            {
                string[] D_parts = ip.Split('.');
                int D_fin = Convert.ToInt16(D_parts[3]);
                DA1 = D_fin.ToString("x2").ToUpper();
                Header = ICF + RSV + GTC + DNA + DA1 + DA2 + SNA + SA1 + SA2 + SID;
                string cmd_write = "0101";
                string cmd_area;
                switch (memoryAreaType)
                {
                    case "D":
                    case "DM":
                        cmd_area = "82";
                        break;
                    case "CIO":
                        cmd_area = "B0";
                        break;
                    case "W":
                        cmd_area = "B1";
                        break;
                    case "H":
                        cmd_area = "B2";
                        break;
                    default:
                        cmd_area = "82";
                        break;
                }
                string cmd_startaddress = dmnum.ToString("x4");
                string cmd_byteempty = "00";
                string cmd_wordnumber = NumberRegiterRead.ToString("x4");
                CMND = Header + cmd_write + cmd_area + cmd_startaddress + cmd_byteempty + cmd_wordnumber;
                ByteArray = new byte[CMND.Length / 2];
                for (X = 0; X < CMND.Length; X += 2)
                {
                    tmp1 = CMND.Substring(X, 2);
                    ByteArray[Cnt] = Convert.ToByte(tmp1, 16);
                    Cnt += 1;
                }
                ByteArray[4] = Address[0];
                ByteArray[7] = Address[1];
                if (Connected)
                {
                    udpClient_nx102.Send(ByteArray, ByteArray.Length);
                    myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                    Result = ReadDM_Received_Data(myByte, myByte.Length);
                    if (Result.Split(' ').Length != NumberRegiterRead) Result = "";
                    Result = ConvertPlcWordsToFloat(Result);
                }
            }
            catch (Exception)
            {
                Result = "";//Có lỗi cho đọc lại
            }
            while (String.IsNullOrEmpty(Result))
            {
                try
                {
                    if (Connected)
                    {
                        udpClient_nx102.Send(ByteArray, ByteArray.Length);
                        myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                        Result = ReadDM_Received_Data(myByte, myByte.Length);
                        if (Result.Split(' ').Length != NumberRegiterRead) Result = "";
                        Result = ConvertPlcWordsToFloat(Result);
                    }
                }
                catch (Exception)
                {
                    Result = "";//Có lỗi cho đọc lại
                }
            }
            return Result;
        }
        public bool WriteFloat(string memoryAreaType, int dmnum, string value)
        {
            Thread.Sleep(10);
            string[] data = value.Split(' ').ToArray();
            ushort[] intArray = ConvertFloatToPlcWords(data.Select(float.Parse).ToArray());
            byte[] ByteArray = new byte[1024];
            byte[] myByte = new byte[1024];
            List<byte> Commandlist = new List<byte>();
            bool writeSuccess = false;
            byte[] CommandExp = new byte[]
            {
                0x80, 0x00, 0x02, 0x00, 0x96,
                0x00, 0x00, 0xC0, 0x00, 0x00,
                0x01, 0x02, 0x82, 0x1B, 0x58,
                0x00, 0x00, 0x01,
                0x00,0x01
            };
            try
            {
                CommandExp[4] = Address[0];
                CommandExp[7] = Address[1];
                switch (memoryAreaType)
                {
                    case "D":
                    case "DM":
                        CommandExp[12] = 0x82;
                        break;
                    case "CIO":
                        CommandExp[12] = 0xB0;
                        break;
                    case "W":
                        CommandExp[12] = 0xB1;
                        break;
                    case "H":
                        CommandExp[12] = 0xB2;
                        break;
                }
                CommandExp[13] = (byte)(dmnum >> 8);
                CommandExp[14] = (byte)(dmnum & 0xff);
                CommandExp[15] = 0x00;
                CommandExp[16] = (byte)(intArray.Length >> 8);
                CommandExp[17] = (byte)(intArray.Length & 0xff);
                Commandlist.AddRange(CommandExp);

                for (int i = 0; i < intArray.Length; i++)
                {
                    if (i == 0)
                    {
                        Commandlist[Commandlist.Count - 2] = (byte)(intArray[i] >> 8);
                        Commandlist[Commandlist.Count - 1] = (byte)(intArray[i] & 0xff);
                    }
                    else
                    {
                        Commandlist.Add((byte)(intArray[i] >> 8));
                        Commandlist.Add((byte)(intArray[i] & 0xff));
                    }
                }
                ByteArray = Commandlist.ToArray();
                if (Connected)
                {
                    udpClient_nx102.Send(ByteArray, ByteArray.Length);
                    myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                    writeSuccess = WriteDM_Received_Data(myByte);
                }
            }
            catch (Exception)
            {
                writeSuccess = false;
            }
            while (!writeSuccess)
            {
                try
                {
                    if (Connected)
                    {
                        udpClient_nx102.Send(ByteArray, ByteArray.Length);
                        myByte = udpClient_nx102.Receive(ref RemoteIpEndPoint_read_bytes);
                        writeSuccess = WriteDM_Received_Data(myByte);
                    }
                }
                catch (Exception)
                {
                    writeSuccess = false;
                }
            }
            return writeSuccess;
        }
        private bool WriteDM_Received_Data(Byte[] receivedArray)
        {
            if (receivedArray[12] == 0 && receivedArray[13] == 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        private string ReadDM_Received_Data(Byte[] receivedArray, int receivedQuantity)
        {
            if (receivedArray[12] != 0 || receivedArray[13] != 0)
            {
                ColorConsole.WriteLine($@"Kết quả trả về báo lỗi!");
                return "";
            }
            byte[] bytes = new byte[receivedQuantity - 14];
            Array.Copy(receivedArray, 14, bytes, 0, bytes.Length);
            var dataUint16 = ConvertReceiceDataToUInt16(bytes);
            return Byte_String.ArrToString(dataUint16);
        }
        private ushort[] ConvertReceiceDataToUInt16(byte[] data)
        {
            ushort[] zhi = new ushort[] { };
            try
            {
                if (data.Length > 0)
                {
                    int len = (data.Length) / 2;
                    try
                    {
                        zhi = new ushort[len];
                        for (int i = 0; i < len; i++)
                        {
                            zhi[i] = Convert.ToUInt16((data[i * 2] << 8) + data[1 + i * 2]);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {

            }
            return zhi;
        }
        private byte[] ReverseBitsInArray(byte[] array)
        {
            byte[] reversedArray = new byte[array.Length];
            for (int i = 0; i < array.Length; i++)
            {
                if (i % 2 == 0)
                {
                    reversedArray[i] = array[i + 1];
                }
                else
                {
                    reversedArray[i] = array[i - 1];
                }
            }
            return reversedArray;
        }
        private string ConvertPlcWordsToFloat(string data)
        {
            string Result = "";
            if (!String.IsNullOrEmpty(data))
            {
                ushort[] intArray = data.Split(' ').Select(ushort.Parse).ToArray();
                string[] strings = new string[intArray.Length / 2];
                for (int i = 0; i < intArray.Length / 2; i++)
                {
                    // Tạo mảng byte từ hai từ 16-bit
                    byte[] floatBytes = new byte[4];

                    // Copy giá trị từ word1 và word2 vào mảng byte
                    BitConverter.GetBytes(intArray[i * 2]).CopyTo(floatBytes, 0);
                    BitConverter.GetBytes(intArray[i * 2 + 1]).CopyTo(floatBytes, 2);
                    // Chuyển đổi mảng byte thành giá trị float
                    strings[i] = Math.Round(BitConverter.ToSingle(floatBytes, 0), 3).ToString();
                }
                Result = String.Join(" ", strings);
            }
            return Result;
        }
        private ushort[] ConvertFloatToPlcWords(float[] inputs) // covert tọa độ X,Y 
        {
            ushort[] Result = new ushort[inputs.Length * 2];
            if (inputs.Length > 0)
            {
                for (int i = 0; i < inputs.Length; i++)
                {
                    // Chuyển đổi float sang một mảng byte (4 byte)
                    byte[] floatBytes = BitConverter.GetBytes(inputs[i]);
                    // Kết hợp 2 byte đầu thành word1 (16 bit đầu tiên)
                    Result[i * 2] = BitConverter.ToUInt16(floatBytes, 0);
                    // Kết hợp 2 byte cuối thành word2 (16 bit sau)
                    Result[i * 2 + 1] = BitConverter.ToUInt16(floatBytes, 2);
                }
            }
            return Result;
        }
    }
}
