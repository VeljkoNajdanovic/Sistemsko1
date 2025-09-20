using Nancy.Helpers;
using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Web; 

namespace MovieSearchServer
{
    public class HttpServer
    {
        private readonly HttpListener _listener;
        private readonly Logger _logger = new Logger("server_log.txt");
        private readonly Cache _cache;
        private readonly TMDBClient _tmdb;
        private volatile bool _running;

        public HttpServer(string url, string tmdbApiKey, TimeSpan cacheTtl)
        {
            _listener = new HttpListener();
            _listener.Prefixes.Add(url);
            _cache = new Cache(cacheTtl);
            _tmdb = new TMDBClient(tmdbApiKey);
        }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _listener.Start();
            var t = new Thread(ListenLoop) { IsBackground = true };
            t.Start();
        }

        public void Stop()
        {
            _running = false;
            try { _listener.Stop(); } catch { /* ignore */ }
            _tmdb.Dispose();
        }

        private void ListenLoop()
        {
            while (_running)
            {
                HttpListenerContext ctx = null;
                try { ctx = _listener.GetContext(); }
                catch (HttpListenerException) { if (!_running) break; }
                catch (Exception ex) { _logger.LogError("GetContext", ex.ToString()); }

                if (ctx != null) ThreadPool.QueueUserWorkItem(ProcessRequest, ctx);
            }
        }

        private void ProcessRequest(object state)
        {
            var context = (HttpListenerContext)state;
            var req = context.Request;
            var res = context.Response;

            _logger.LogRequest($"{req.HttpMethod} {req.Url}");

            try
            {
                if (req.HttpMethod != "GET")
                {
                    WriteHtml(res, 405, "<h2>405 – Dozvoljen je samo GET.</h2>");
                    _logger.LogError("MethodNotAllowed", "Samo GET je podržan");
                    return;
                }

                if (req.Url.AbsolutePath.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase))
                {
                    res.StatusCode = 204; res.Close(); return;
                }

                var qs = HttpUtility.ParseQueryString(req.Url.Query); 
                var query = (qs["query"] ?? "").Trim();
                if (string.IsNullOrWhiteSpace(query))
                {
                    WriteHtml(res, 400, "<h2>400 – Parametar <code>query</code> je obavezan.</h2>");
                    _logger.LogError("BadRequest", "Nedostaje query");
                    return;
                }

                var year = qs["year"];
                var language = qs["language"];
                var includeAdult = qs["include_adult"];
                var page = qs["page"];

                var cacheKey = req.Url.PathAndQuery;

                if (_cache.TryGet(cacheKey, out var cachedHtml))
                {
                    res.Headers["X-Cache"] = "HIT";
                    WriteHtml(res, 200, cachedHtml);
                    _logger.LogSuccess($"CACHE HIT ({cacheKey})");
                    return;
                }

                var sw = System.Diagnostics.Stopwatch.StartNew();
                var html = _tmdb.SearchMoviesAsHtml(query, year, language, includeAdult, page);
                sw.Stop();

                if (html == null)
                {
                    WriteHtml(res, 404, $"<h2>404 – Nema filmova za upit: <em>{WebUtility.HtmlEncode(query)}</em></h2>");
                    _logger.LogError("NotFound", $"query={query}");
                    return;
                }

                _cache.Put(cacheKey, html);
                res.Headers["X-Cache"] = "MISS";
                res.Headers["X-Backend-Time-ms"] = sw.ElapsedMilliseconds.ToString();
                WriteHtml(res, 200, html);
                _logger.LogSuccess($"Odgovor poslat (MISS, {sw.ElapsedMilliseconds}ms)");
            }
            catch (Exception ex)
            {
                WriteHtml(res, 500, "<h2>500 – Interna greška servera.</h2>");
                _logger.LogError("Exception", ex.ToString());
            }
        }

        private static void WriteHtml(HttpListenerResponse res, int status, string html)
        {
            res.StatusCode = status;
            res.ContentType = "text/html; charset=utf-8";
            var bytes = Encoding.UTF8.GetBytes(html ?? "");
            res.ContentLength64 = bytes.Length;
            using (var o = res.OutputStream) { o.Write(bytes, 0, bytes.Length); }
        }
    }
}
