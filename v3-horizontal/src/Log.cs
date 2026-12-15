using System;
using System.IO;
using System.Text;

namespace Punkim
{
    internal static class Log
    {
        private static readonly object Gate = new object();

        public static void Write(string context, Exception ex)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "punkim_error.log");
                StringBuilder text = new StringBuilder();
                text.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                text.Append(" [");
                text.Append(context);
                text.Append("] ");
                if (ex == null)
                    text.Append("(sem excecao)");
                else
                    text.Append(ex.ToString());
                text.AppendLine();
                text.AppendLine("---");
                lock (Gate)
                {
                    File.AppendAllText(path, text.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
            }
        }
    }
}
