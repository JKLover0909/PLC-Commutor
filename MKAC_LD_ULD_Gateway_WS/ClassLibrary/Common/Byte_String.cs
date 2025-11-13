using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ClassLibrary.Common.Omron
{
    public class Byte_String
    {
        /// <summary>
        /// Byte与ascll互转
        /// </summary> 
        public static string Byte_ascll(string data, bool isByte)
        {
            if (isByte)
                return StringTObytestr(data);
            else
                return EncodingByteTOStr(strTObyte(data));
        }

        /// <summary>
        /// 十六进制转ASCLL
        /// </summary>
        /// <param name="a">要转换的数据</param>
        /// <returns></returns>
        public static byte shiliouTOascii(int a) //十六进制转ASCII码 出错返回255 
        {
            byte b;
            if (a < 16)
            {
                b = (byte)(a % 16);
            }
            else if (a <= 70)                 // A-F
            {
                b = (byte)(a - 65 + 10);
            }
            else                            //a-f
            {
                b = (byte)(a - 97 + 10);
            }
            if (b <= 9)                //如果输入的数据是数值
                return (byte)(b + 48);
            else if (b >= 10 & b <= 15) //如果输入的数据字大余10或是（A-F, a-f）
                return (byte)(b + 65 - 10);
            else
                return 255;
        }

        /// <summary>
        /// 将字节数组转化为16进制字符串方式显示
        /// </summary>
        /// <param name="a"></param>
        /// <returns></returns>
        public static string byteTOstr(byte[] a)
        {
            StringBuilder str = new StringBuilder();
            for (int i = 0; i < a.Length; i++)
            {
                if (i != 0) str.Append(" ");
                str.Append(a[i].ToString("X2"));
            }
            return str.ToString();
        }

        /// <summary>
        /// 将字符串转换成16进制字符串显示
        /// </summary>
        /// <param name="ascll"></param>
        /// <returns></returns>
        public static string StringTObytestr(string ascll)
        {
            try
            {
                byte[] zhi = Encoding.ASCII.GetBytes(ascll);
                return byteTOstr(zhi);
            }
            catch
            {
                return null;
            }


        }

        /// <summary>
        /// 将16进制数据转成ASCLL文本
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static string StringbyteTOstring(string str)
        {
            byte[] zhi = strTObyte(str);
            return Encoding.ASCII.GetString(zhi);
        }

        /// <summary>
        /// 16进制字符串转在字节数组
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static byte[] strTObyte(string str)
        {
            if (str == null) return new byte[] { };

            string inputdate = Regex.Replace(str, " +", " ").Trim();//输入数据提取
            if (inputdate == string.Empty)
            {
                return new byte[] { };
            }
            string[] date = inputdate.Split(' ');//数据读取字符数组
            byte[] shu = new byte[date.Length];  //数据读取
            try
            {
                for (int i = 0; i < shu.Length; i++)
                    shu[i] = Convert.ToByte(date[i], 16);
            }
            catch
            {
                return new byte[] { };
            }
            return shu;
        }

        /// <summary>
        /// 将输入字符串 用空格分成int数组
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static int[] strTOintbyte(string str)
        {
            if (str == null) return new int[] { };

            string inputdate = Regex.Replace(str, " +", " ").Trim();//输入数据提取
            if (inputdate == string.Empty)
            {
                return new int[] { };
            }
            string[] date = inputdate.Split(' ');//数据读取字符数组
            int[] shu = new int[date.Length];  //数据读取
            try
            {
                for (int i = 0; i < shu.Length; i++)
                    shu[i] = Convert.ToInt16(date[i]);
            }
            catch
            {
                return new int[] { };
            }
            return shu;
        }

        /// <summary>
        /// 将数组集全转换为显示文本
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static string ArrToString(Array data)
        {

            StringBuilder sb = new StringBuilder();
            foreach (object obj in data)
                sb.Append(obj.ToString() + " ");
            //for (int i = 0; i < data.Length; i++)
            //    sb.Append(data[i].ToString()+" "); 
            return sb.ToString().Trim();
        }


        /// <summary>
        /// 字符串转字节数组
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static byte[] EncodingStrTObyte(string str)
        {

            byte[] returndata;
            try
            {
                returndata = Encoding.ASCII.GetBytes(str);
            }
            catch
            {
                returndata = new byte[] { };
            }
            return returndata;

        }

        /// <summary>
        /// 字节数组转字符串
        /// </summary>
        /// <param name="byt"></param>
        /// <returns></returns>
        public static string EncodingByteTOStr(byte[] byt)
        {
            return Encoding.ASCII.GetString(byt);
        }
    }
}
