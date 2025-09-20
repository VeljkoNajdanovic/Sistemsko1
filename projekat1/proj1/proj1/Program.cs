using System;
using System.Threading;

namespace MovieSearchServer
{
    class Program
    {
        private static HttpServer _server;

        static void Main(string[] args)
        {
            var apiKeyFromEnv = Environment.GetEnvironmentVariable("e0816cc885a7ba88e27c1110552419ef");
            var apiKey = !string.IsNullOrWhiteSpace(apiKeyFromEnv)
                ? apiKeyFromEnv
                : "e0816cc885a7ba88e27c1110552419ef";

            _server = new HttpServer("http://localhost:8080/", apiKey, TimeSpan.FromMinutes(30));
            _server.Start();

            Console.WriteLine("Server pokrenut na http://localhost:8080/  (CTRL+C za izlaz)");
            var quit = new ManualResetEvent(false);
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; quit.Set(); };
            quit.WaitOne();

            _server.Stop();
        }
    }
}

