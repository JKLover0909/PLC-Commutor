using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.PLC.Omron
{
    public class Test
    {
        private UdpClient udpClient_nx102 = new UdpClient();
        private bool connect = false;

        public Test(UdpClient udpClient_nx102, bool connect)
        {
            this.udpClient_nx102 = udpClient_nx102;
            this.connect = connect;
        }

        

        public string ReadFromDPLC(UdpClient client, int sor, int des, int adr, int num_bytes)
        {
            string ReadFromDPLC = "";
            try
            {
                byte[] read_bytes = new byte[18];

                read_bytes[0] = 0x80;
                read_bytes[1] = 0x00;
                read_bytes[2] = 0x03;
                read_bytes[3] = 0x00;
                read_bytes[4] = BitConverter.GetBytes(des)[0];
                read_bytes[5] = 0x00;
                read_bytes[6] = 0x00;
                read_bytes[7] = BitConverter.GetBytes(sor)[0];
                read_bytes[8] = 0x00;
                read_bytes[9] = 0x02;
                read_bytes[10] = 0x01;
                read_bytes[11] = 0x01;//read
                read_bytes[12] = 0x82;
                read_bytes[13] = BitConverter.GetBytes(adr)[1];
                read_bytes[14] = BitConverter.GetBytes(adr)[0];
                read_bytes[15] = 0x00;
                read_bytes[16] = BitConverter.GetBytes(num_bytes / 2)[1];
                read_bytes[17] = BitConverter.GetBytes(num_bytes / 2)[0];
                client.Send(read_bytes, read_bytes.Length);
                IPEndPoint RemoteIpEndPoint_read_bytes = new IPEndPoint(IPAddress.Any, 9600);
                string string_read_bytes = ByteArrayToStrings(client.Receive(ref RemoteIpEndPoint_read_bytes)).Remove(0, 28);
                ReadFromDPLC = string_read_bytes;
            }
            catch
            {
                ReadFromDPLC = "";
            }
            return ReadFromDPLC;
        }
        public bool WriteByteToDPLC(UdpClient client, int sor, int des, int adr, string data )
        {
            try
            {
                byte[] bytes = StringToByteArrays(data);
                byte[] write_bytes = new byte[18 + bytes.Length];
                write_bytes[0] = 0x80;
                write_bytes[1] = 0x00;
                write_bytes[2] = 0x03;
                write_bytes[3] = 0x00;
                write_bytes[4] = BitConverter.GetBytes(des)[0];
                write_bytes[5] = 0x00;
                write_bytes[6] = 0x00;
                write_bytes[7] = BitConverter.GetBytes(sor)[0];
                write_bytes[8] = 0x00;
                write_bytes[9] = 0x02;
                write_bytes[10] = 0x01;
                write_bytes[11] = 0x02;//write
                write_bytes[12] = 0x82;
                write_bytes[13] = BitConverter.GetBytes(adr)[1];
                write_bytes[14] = BitConverter.GetBytes(adr)[0];
                write_bytes[15] = 0x00;

                write_bytes[16] = BitConverter.GetBytes(bytes.Length / 2)[1];
                write_bytes[17] = BitConverter.GetBytes(bytes.Length / 2)[0];

                int write_bytes_count = 18;
                int bytes_count = 0;
                for (write_bytes_count = 18; write_bytes_count < 18 + bytes.Length;)
                {
                    write_bytes[write_bytes_count] = bytes[bytes_count];
                    write_bytes[write_bytes_count + 1] = bytes[bytes_count + 1];
                    write_bytes_count = write_bytes_count + 2;
                    bytes_count = bytes_count + 2;
                }
                client.Send(write_bytes, write_bytes.Length);
                IPEndPoint RemoteIpEndPoint_write_bytes = new IPEndPoint(IPAddress.Any, 9600);
                string string_write_bytes = ByteArrayToStrings(client.Receive(ref RemoteIpEndPoint_write_bytes)).Remove(0, 28);
                return true;
            }
            catch
            { return false; }
        }
        private string ByteArrayToStrings(byte[] ba)
        {
            StringBuilder hex = new StringBuilder(ba.Length * 2);
            foreach (byte b in ba)
                hex.AppendFormat("{0:x2}", b);
            return hex.ToString();
        }
        private byte[] StringToByteArrays(string hex)
        {
            return Enumerable.Range(0, hex.Length)
                             .Where(x => x % 2 == 0)
                             .Select(x => Convert.ToByte(hex.Substring(x, 2), 16))
                             .ToArray();
        }
    }
}
