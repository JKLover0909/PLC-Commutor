using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ClassLibrary.Common
{
    public class ColorConsole
    {

        //  ######   #######  ##        #######  ########
        // ##    ## ##     ## ##       ##     ## ##     ##
        // ##       ##     ## ##       ##     ## ##     ##
        // ##       ##     ## ##       ##     ## ########
        // ##       ##     ## ##       ##     ## ##   ##
        // ##    ## ##     ## ##       ##     ## ##    ##
        //  ######   #######  ########  #######  ##     ##

        private static string pathColorConsole = EditAppConfig.GetSetting("pathFolder");
        public static void Print(string filePath, int lineNumber, string text, ConsoleColor? color = null)
        {
            string _type = "       ";
            switch (color.ToString().ToUpper())
            {
                case "GREEN": _type = "SUCCESS"; break;
                case "RED": _type = "ERROR  "; break;
                case "DARKYELLOW": _type = "WARN   "; break;
                case "BLUE": _type = "INFO   "; break;
            }

            if (color.HasValue)
            {
                filePath = filePath.ToUpper().Replace(pathColorConsole.ToUpper(), "");
                var oldColor = System.Console.ForegroundColor;
                if (color == oldColor)
                    Console.WriteLine(text);
                else
                {
                    Write(filePath + ":");
                    Write(lineNumber.ToString());
                    Write($@" | ");

                    Console.ForegroundColor = color.Value;
                    Console.WriteLine(text);
                    Console.ForegroundColor = oldColor;
                }
            }
            else
                Console.WriteLine(text);
            if (EditAppConfig.GetSetting("ShowLineNumberInLog").ToUpper() == "TRUE")
            {
                WriteLog.Write(_type, $@"- {text} <{filePath}:{lineNumber}>");
            }
            else
            {
                WriteLog.Write(_type, $@" - {text}");
            }
        }

        public static class VisualStudioProvider
        {
            public static DirectoryInfo TryGetSolutionDirectoryInfo(string currentPath = null)
            {
                var directory = new DirectoryInfo(
                    currentPath ?? Directory.GetCurrentDirectory());
                while (directory != null && !directory.GetFiles("*.sln").Any())
                {
                    directory = directory.Parent;
                }
                return directory;
            }
        }




        public static void WriteLine(string text, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            Print(filePath, lineNumber, text, ConsoleColor.White);
        }


        public static void Write(string text, ConsoleColor? color = null)
        {



            if (color.HasValue)
            {
                var oldColor = System.Console.ForegroundColor;
                if (color == oldColor)
                    Console.Write(text);
                else
                {
                    Console.ForegroundColor = color.Value;
                    Console.Write(text);
                    Console.ForegroundColor = oldColor;
                }
            }
            else
                Console.Write(text);
        }

        /// <summary>
        /// Writes out a line with color specified as a string
        /// </summary>
        /// <param name="text">Text to write</param>
        /// <param name="color">A console color. Must match ConsoleColors collection names (case insensitive)</param>
        public static void Write(string text, string color)
        {
            if (string.IsNullOrEmpty(color))
            {
                Write(text);
                return;
            }

            if (!ConsoleColor.TryParse(color, true, out ConsoleColor col))
            {
                Write(text);
            }
            else
            {
                Write(text, col);
            }
        }

        #region Wrappers and Templates


        /// <summary>
        /// Writes a line of header text wrapped in a in a pair of lines of dashes:
        /// -----------
        /// Header Text
        /// -----------
        /// and allows you to specify a color for the header. The dashes are colored
        /// </summary>
        /// <param name="headerText">Header text to display</param>
        /// <param name="wrapperChar">wrapper character (-)</param>
        /// <param name="headerColor">Color for header text (yellow)</param>
        /// <param name="dashColor">Color for dashes (gray)</param>
        public static void WriteWrappedHeader(string headerText,
                                                char wrapperChar = '-',
                                                ConsoleColor headerColor = ConsoleColor.Yellow,
                                                ConsoleColor dashColor = ConsoleColor.DarkGray)
        {
            if (string.IsNullOrEmpty(headerText))
                return;

            string line = new string(wrapperChar, headerText.Length);

            //WriteLine(line, dashColor);
            //WriteLine(headerText, headerColor);
            //WriteLine(line, dashColor);
        }

        private static Lazy<Regex> colorBlockRegEx = new Lazy<Regex>(
            () => new Regex("\\[(?<color>.*?)\\](?<text>[^[]*)\\[/\\k<color>\\]", RegexOptions.IgnoreCase),
            isThreadSafe: true);

        /// <summary>
        /// Allows a string to be written with embedded color values using:
        /// This is [red]Red[/red] text and this is [cyan]Blue[/blue] text
        /// </summary>
        /// <param name="text">Text to display</param>
        /// <param name="baseTextColor">Base text color</param>
        public static void WriteEmbeddedColorLine(string text, ConsoleColor? baseTextColor = null)
        {
            if (baseTextColor == null)
                baseTextColor = Console.ForegroundColor;

            if (string.IsNullOrEmpty(text))
            {
                //WriteLine(string.Empty);
                return;
            }

            int at = text.IndexOf("[");
            int at2 = text.IndexOf("]");
            if (at == -1 || at2 <= at)
            {
                // WriteLine(text, baseTextColor);
                return;
            }

            while (true)
            {
                var match = colorBlockRegEx.Value.Match(text);
                if (match.Length < 1)
                {
                    Write(text, baseTextColor);
                    break;
                }

                // write up to expression
                Write(text.Substring(0, match.Index), baseTextColor);

                // strip out the expression
                string highlightText = match.Groups["text"].Value;
                string colorVal = match.Groups["color"].Value;

                Write(highlightText, colorVal);

                // remainder of string
                text = text.Substring(match.Index + match.Value.Length);
            }

            Console.WriteLine();
        }

        #endregion

        #region Success, Error, Info, Warning Wrappers

        public static void Success(string text, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            Print(filePath, lineNumber, text, ConsoleColor.Green);
        }

        public static void Error(string text, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            Print(filePath, lineNumber, text, ConsoleColor.Red);
        }

        public static void Warn(string text, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            Print(filePath, lineNumber, text, ConsoleColor.DarkYellow);
        }

        public static void Info(string text, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            Print(filePath, lineNumber, text, ConsoleColor.Blue);
        }

        public static void Start([CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            Print(filePath, lineNumber, "START", ConsoleColor.Yellow);
        }

        public static void Table(DataTable data, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        {
            string[] columnNames = data.Columns.Cast<DataColumn>()
                         .Select(x => x.ColumnName)
                         .ToArray();
            DataRow[] rows = data.Select();
            var table = new ConsoleTable(columnNames);
            foreach (DataRow row in rows)
            {
                table.AddRow(row.ItemArray);
            }
            filePath = filePath.Replace(pathColorConsole, "");
            if (data.Rows.Count > 0)
            {
                table.Write(Format.MarkDown, lineNumber, filePath);
            }
        }
        //public static void List(List Lists, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string filePath = null)
        //{
        //    ListtoDataTableConverter converter = new ListtoDataTableConverter();
        //    DataTable dt = converter.ToDataTable(Lists);


        //    Print(filePath, lineNumber, "", ConsoleColor.Blue);
        //    string[] columnNames = data.Columns.Cast<DataColumn>()
        //                 .Select(x => x.ColumnName)
        //                 .ToArray();
        //    DataRow[] rows = data.Select();
        //    var table = new ConsoleTable(columnNames);
        //    foreach (DataRow row in rows)
        //    {
        //table.AddRow(row.ItemArray);
        //    }
        //table.Write(Format.MarkDown);
        //}
        #endregion




















    }


    // ##        #######   ######
    // ##       ##     ## ##    ##
    // ##       ##     ## ##
    // ##       ##     ## ##   ####
    // ##       ##     ## ##    ##
    // ##       ##     ## ##    ##
    // ########  #######   ######

    /*
     * Author: DaTdP
     * Ghi log ra file theo ngày. Dùng để theo dõi xử lý lỗi phát sinh
     * @param {string} _Type - Loại log: INFO, ERROR, WARN, SUCCESS
     * @param {string} _Message - Nội dung cần log
     */
    public class WriteLog
    {
        public static void Write(string _Type, string _Message)
        {
            string _FullMessages = $@"{DateTime.Now.ToString("HH:mm:ss")} {_Type} {_Message}";
            string path = $@"{AppDomain.CurrentDomain.BaseDirectory}\\Logs";


            DirectoryInfo di = new DirectoryInfo($@"{AppDomain.CurrentDomain.BaseDirectory}\\Logs");

            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            string filepath = $@"{path}\\{DateTime.Now.ToString("yyyy_MM_dd")}.log";
            if (!File.Exists(filepath))
            {
                // Tạo file nếu chưa có
                try
                {
                    using (StreamWriter sw = File.CreateText(filepath))
                    {
                        sw.WriteLine(_FullMessages);
                    }
                }
                catch { }
            }
            else
            {
                try
                {
                    using (StreamWriter sw = File.AppendText(filepath))
                    {
                        sw.WriteLine(_FullMessages);
                    }
                }
                catch { }
            }
        }
    }

    public class ConsoleTable
    {
        public IList<object> Columns { get; set; }
        public IList<object[]> Rows { get; protected set; }

        public ConsoleTableOptions Options { get; protected set; }
        public Type[] ColumnTypes { get; private set; }

        public static HashSet<Type> NumericTypes = new HashSet<Type>
        {
            typeof(int),  typeof(double),  typeof(decimal),
            typeof(long), typeof(short),   typeof(sbyte),
            typeof(byte), typeof(ulong),   typeof(ushort),
            typeof(uint), typeof(float)
        };

        public ConsoleTable(params string[] columns)
            : this(new ConsoleTableOptions { Columns = new List<string>(columns) })
        {
        }

        public ConsoleTable(ConsoleTableOptions options)
        {
            Options = options ?? throw new ArgumentNullException("options");
            Rows = new List<object[]>();
            Columns = new List<object>(options.Columns);
        }

        public ConsoleTable AddColumn(IEnumerable<string> names)
        {
            foreach (var name in names)
                Columns.Add(name);

            return this;
        }

        public ConsoleTable AddRow(params object[] values)
        {
            if (values == null)
                throw new ArgumentNullException(nameof(values));

            if (!Columns.Any())
                throw new Exception("Please set the columns first");

            if (Columns.Count != values.Length)
                throw new Exception(
                    $"The number columns in the row ({Columns.Count}) does not match the values ({values.Length})");

            Rows.Add(values);
            return this;
        }

        //public ConsoleTable Configure(Action<ConsoleTableOptions> action)
        //{
        //    action(Options);
        //    return this;
        //}

        //public static ConsoleTable From<T>(IEnumerable<T> values)
        //{
        //    var table = new ConsoleTable
        //    {
        //        ColumnTypes = GetColumnsType<T>().ToArray()
        //    };

        //    var columns = GetColumns<T>();

        //    table.AddColumn(columns);

        //    foreach (
        //        var propertyValues
        //        in values.Select(value => columns.Select(column => GetColumnValue<T>(value, column)))
        //    ) table.AddRow(propertyValues.ToArray());

        //    return table;
        //}

        //public override string ToString()
        //{
        //    var builder = new StringBuilder();

        //    // find the longest column by searching each row
        //    var columnLengths = ColumnLengths();

        //    // set right alinment if is a number
        //    var columnAlignment = Enumerable.Range(0, Columns.Count)
        //        .Select(GetNumberAlignment)
        //        .ToList();

        //    // create the string format with padding
        //    var format = Enumerable.Range(0, Columns.Count)
        //        .Select(i => " | {" + i + "," + columnAlignment[i] + columnLengths[i] + "}")
        //        .Aggregate((s, a) => s + a) + " |";

        //    // find the longest formatted line
        //    var maxRowLength = Math.Max(0, Rows.Any() ? Rows.Max(row => string.Format(format, row).Length) : 0);
        //    var columnHeaders = string.Format(format, Columns.ToArray());

        //    // longest line is greater of formatted columnHeader and longest row
        //    var longestLine = Math.Max(maxRowLength, columnHeaders.Length);

        //    // add each row
        //    var results = Rows.Select(row => string.Format(format, row)).ToList();

        //    // create the divider
        //    var divider = " " + string.Join("", Enumerable.Repeat("-", longestLine - 1)) + " ";

        //    builder.AppendLine(divider);
        //    builder.AppendLine(columnHeaders);

        //    foreach (var row in results)
        //    {
        //        builder.AppendLine(divider);
        //        builder.AppendLine(row);
        //    }

        //    builder.AppendLine(divider);

        //    if (Options.EnableCount)
        //    {
        //        builder.AppendLine("");
        //        builder.AppendFormat(" Count: {0}", Rows.Count);
        //    }

        //    return builder.ToString();
        //}

        public string ToMarkDownString()
        {
            return ToMarkDownString('|');
        }

        private string ToMarkDownString(char delimiter)
        {
            var builder = new StringBuilder();

            // find the longest column by searching each row
            var columnLengths = ColumnLengths();

            // create the string format with padding
            var format = Format(columnLengths, delimiter);

            // find the longest formatted line
            var columnHeaders = string.Format(format, Columns.ToArray());

            // add each row
            var results = Rows.Select(row => string.Format(format, row)).ToList();

            // create the divider
            var divider = Regex.Replace(columnHeaders, @"[^|]", "-");

            builder.AppendLine(columnHeaders);
            builder.AppendLine(divider);
            results.ForEach(row => builder.AppendLine(row));

            return builder.ToString();
        }




        private string Format(List<int> columnLengths, char delimiter = '|')
        {
            // set right alinment if is a number
            var columnAlignment = Enumerable.Range(0, Columns.Count)
                .Select(GetNumberAlignment)
                .ToList();

            var delimiterStr = delimiter == char.MinValue ? string.Empty : delimiter.ToString();
            var format = (Enumerable.Range(0, Columns.Count)
                .Select(i => " " + delimiterStr + " {" + i + "," + columnAlignment[i] + columnLengths[i] + "}")
                .Aggregate((s, a) => s + a) + " " + delimiterStr).Trim();
            return format;
        }

        private string GetNumberAlignment(int i)
        {
            return Options.NumberAlignment == Alignment.Right
                    && ColumnTypes != null
                    && NumericTypes.Contains(ColumnTypes[i])
                ? ""
                : "-";
        }

        private List<int> ColumnLengths()
        {
            var columnLengths = Columns
                .Select((t, i) => Rows.Select(x => x[i])
                    .Union(new[] { Columns[i] })
                    .Where(x => x != null)
                    .Select(x => x.ToString().Length).Max())
                .ToList();
            return columnLengths;
        }

        public void Write(Format format, int lineNumber, string filePath)
        {
            string str = ToMarkDownString();
            Options.OutputTo.WriteLine(str);
            if (EditAppConfig.GetSetting("ShowLineNumberInLog").ToUpper() == "TRUE")
            {
                WriteLog.Write(" ", $@"<{filePath}:{lineNumber}>" + "\n" + str);
            }
            else
            {
                WriteLog.Write(" ", "\n" + str);
            }
        }

        private static IEnumerable<string> GetColumns<T>()
        {
            return typeof(T).GetProperties().Select(x => x.Name).ToArray();
        }

        private static object GetColumnValue<T>(object target, string column)
        {
            return typeof(T).GetProperty(column).GetValue(target, null);
        }

        private static IEnumerable<Type> GetColumnsType<T>()
        {
            return typeof(T).GetProperties().Select(x => x.PropertyType).ToArray();
        }
    }

    public class ConsoleTableOptions
    {
        public IEnumerable<string> Columns { get; set; } = new List<string>();
        public bool EnableCount { get; set; } = true;

        /// <summary>
        /// Enable only from a list of objects
        /// </summary>
        public Alignment NumberAlignment { get; set; } = Alignment.Left;

        /// <summary>
        /// The <see cref="TextWriter"/> to write to. Defaults to <see cref="Console.Out"/>.
        /// </summary>
        public TextWriter OutputTo { get; set; } = Console.Out;
    }

    public enum Format
    {
        Default = 0,
        MarkDown = 1,
        Alternative = 2,
        Minimal = 3
    }

    public enum Alignment
    {
        Left,
        Right
    }



    public class ListtoDataTableConverter
    {
        public DataTable ToDataTable<T>(List<T> items)
        {
            DataTable dataTable = new DataTable(typeof(T).Name);
            //Get all the properties
            PropertyInfo[] Props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (PropertyInfo prop in Props)
            {
                //Setting column names as Property names
                dataTable.Columns.Add(prop.Name);
            }
            foreach (T item in items)
            {
                var values = new object[Props.Length];
                for (int i = 0; i < Props.Length; i++)
                {
                    //inserting property values to datatable rows
                    values[i] = Props[i].GetValue(item, null);
                }
                dataTable.Rows.Add(values);
            }
            //put a breakpoint here and check datatable
            return dataTable;
        }
    }
}
