using Nancy.Helpers;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Web;

namespace MovieSearchServer
{
    public sealed class TMDBClient : IDisposable
    {
        private readonly string _apiKey;
        private readonly HttpClient _http;

        public TMDBClient(string apiKey)
        {
            _apiKey = apiKey ?? "";
            _http = new HttpClient { BaseAddress = new Uri("https://api.themoviedb.org/3/") };
        }

        public void Dispose() => _http?.Dispose(); 

     
        public string SearchMoviesAsHtml(string query, string year, string language, string includeAdult, string page)
        {
            var qb = HttpUtility.ParseQueryString("");
            qb["query"] = query;
            if (!string.IsNullOrWhiteSpace(year)) qb["year"] = year;
            if (!string.IsNullOrWhiteSpace(language)) qb["language"] = language;
            if (!string.IsNullOrWhiteSpace(includeAdult)) qb["include_adult"] = includeAdult;
            if (!string.IsNullOrWhiteSpace(page)) qb["page"] = page;
            qb["api_key"] = _apiKey;

            var url = "search/movie?" + qb.ToString();

            HttpResponseMessage resp;
            try { resp = _http.GetAsync(url).GetAwaiter().GetResult(); }
            catch { return null; }

            if (!resp.IsSuccessStatusCode) return null;

            var json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            try
            {
                var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                    return null;

               
                var sb = new StringBuilder();
                sb.Append("<!doctype html><html><head><meta charset='utf-8'><title>Rezultati</title></head><body>");
                sb.Append("<h1>Rezultati</h1>");

                foreach (var it in results.EnumerateArray())
                {
                    var title = it.TryGetProperty("title", out var t) ? WebUtility.HtmlEncode(t.GetString()) : "(bez naslova)";
                    var overview = it.TryGetProperty("overview", out var o) ? WebUtility.HtmlEncode(o.GetString()) : "";
                    var date = it.TryGetProperty("release_date", out var d) ? d.GetString() : "";
                    var yearOnly = (date?.Length >= 4) ? date.Substring(0, 4) : "";
                    var vote = it.TryGetProperty("vote_average", out var v) ? v.GetDouble().ToString("0.0") : "-";
                    string posterUrl = null;
                    if (it.TryGetProperty("poster_path", out var p) && p.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(p.GetString()))
                        posterUrl = "https://image.tmdb.org/t/p/w185" + p.GetString();

                    sb.Append("<div style='margin:12px 0; display:grid; grid-template-columns:120px 1fr; gap:12px;'>");
                    if (posterUrl != null)
                        sb.Append($"<img src='{posterUrl}' alt='poster' style='width:120px;height:180px;object-fit:cover;border:1px solid #ddd;border-radius:6px'/>");
                    else
                        sb.Append("<div style='width:120px;height:180px;border:1px dashed #ccc;border-radius:6px;display:flex;align-items:center;justify-content:center;color:#aaa'>N/A</div>");

                    sb.Append("<div>");
                    sb.Append($"<h2 style='margin:0'>{title}{(string.IsNullOrEmpty(yearOnly) ? "" : $" <small>({yearOnly})</small>")}</h2>");
                    if (!string.IsNullOrWhiteSpace(overview))
                        sb.Append($"<div style='color:#444'>{overview}</div>");
                    sb.Append($"<div style='color:#555;font-size:14px;margin-top:6px'>Ocena: {vote}</div>");
                    sb.Append("</div></div>");
                }

                sb.Append("</body></html>");
                return sb.ToString();
            }
            catch { return null; }
        }
    }
}
