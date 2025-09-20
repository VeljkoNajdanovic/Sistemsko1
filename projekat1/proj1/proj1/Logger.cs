using System;
using System.IO;
using System.Text;

namespace MovieSearchServer
{
    public class Logger
    {
        private readonly string _path;
        private readonly object _lock = new object();

        public Logger(string path) => _path = path;

        private void Write(string level, string msg)
        {
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {level}: {msg}";
            lock (_lock)
            {
                File.AppendAllText(_path, line + Environment.NewLine, Encoding.UTF8);
            }
            Console.WriteLine(line);
        }

        public void LogRequest(string msg) => Write("REQUEST", msg);
        public void LogSuccess(string msg) => Write("SUCCESS", msg);
        public void LogError(string where, string msg) => Write("ERROR", $"{where}: {msg}");
    }
}
