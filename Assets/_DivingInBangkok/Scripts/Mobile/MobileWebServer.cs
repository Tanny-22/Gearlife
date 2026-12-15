using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace DivingInBangkok
{
    internal sealed class MobileWebServer : IDisposable
    {
        private const int MaxBody = 1024;
        private static readonly UTF8Encoding Utf8 = new(false, true);
        private readonly HttpListener listener = new();
        private readonly CancellationTokenSource stop = new();
        private readonly Dictionary<string, (byte[] bytes, string mime)> pages = new();
        private readonly MobileSession session;
        private readonly string origin, host;
        private int inFlight;

        public MobileWebServer(string address, int port, string folder, MobileSession session, string secureOrigin)
        {
            this.session = session;
            host = address + ":" + port;
            var localOrigin = "http://" + host;
            origin = secureOrigin ?? localOrigin;
            pages["/"] = (File.ReadAllBytes(Path.Combine(folder, "index.html")), "text/html; charset=utf-8");
            pages["/styles.css"] = (File.ReadAllBytes(Path.Combine(folder, "styles.css")), "text/css; charset=utf-8");
            pages["/controller.js"] = (File.ReadAllBytes(Path.Combine(folder, "controller.js")), "text/javascript; charset=utf-8");
            pages["/relay.js"] = (File.ReadAllBytes(Path.Combine(folder, "relay.js")), "text/javascript; charset=utf-8");
            foreach (string font in new[] { "LilitaOne-Regular.ttf", "Kanit-Bold.ttf", "Dangrek-Regular.ttf", "Mitr-Medium.ttf", "Mitr-Regular.ttf" })
            {
                string fontPath = Path.Combine(folder, font);
                if (File.Exists(fontPath)) pages["/" + font] = (File.ReadAllBytes(fontPath), "font/ttf");
            }
            string logoPath = Path.Combine(folder, "logo.png");
            if (File.Exists(logoPath)) pages["/logo.png"] = (File.ReadAllBytes(logoPath), "image/png");
            listener.Prefixes.Add(localOrigin + "/");
            try { listener.Start(); }
            catch { listener.Close(); stop.Dispose(); throw; }
            _ = Listen();
        }

        private async Task Listen()
        {
            while (!stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync().ConfigureAwait(false); }
                catch (Exception error) when (error is HttpListenerException or ObjectDisposedException or InvalidOperationException) { break; }
                if (Interlocked.Increment(ref inFlight) > 12)
                {
                    Interlocked.Decrement(ref inFlight);
                    context.Response.StatusCode = 503;
                    context.Response.Close();
                    continue;
                }
                _ = Handle(context);
            }
        }

        private async Task Handle(HttpListenerContext context)
        {
            var req = context.Request;
            var res = context.Response;
            var path = req.Url.AbsolutePath;
            try
            {
                if (!string.Equals(req.Headers["Host"], host, StringComparison.OrdinalIgnoreCase))
                {
                    res.StatusCode = 403;
                    return;
                }

                if (req.HttpMethod == "GET" && pages.TryGetValue(path, out var page))
                {
                    res.Headers["Permissions-Policy"] = "accelerometer=(self), gyroscope=(self), magnetometer=()";
                    res.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self'; img-src 'self'; font-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
                    await Write(res, page.bytes, page.mime).ConfigureAwait(false);
                    return;
                }

                if (req.HttpMethod == "GET" && path == "/favicon.ico")
                {
                    res.StatusCode = 204;
                    return;
                }

                if (!IsControllerRequest(req))
                {
                    res.StatusCode = 403;
                    return;
                }
                if (req.HttpMethod != "POST")
                {
                    res.StatusCode = 404;
                    return;
                }

                var auth = req.Headers["Authorization"];
                int credentialLength = path == "/join-code" ? 13 : 39;
                if (auth == null || !auth.StartsWith("Bearer ", StringComparison.Ordinal) || auth.Length != credentialLength)
                {
                    res.StatusCode = 401;
                    return;
                }

                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                deadline.CancelAfter(2500);
                var key = auth.Substring(7);
                string json;
                switch (path)
                {
                    case "/join":
                        json = JsonUtility.ToJson(session.Join(key, await ReadBody(req, deadline.Token).ConfigureAwait(false)));
                        break;
                    case "/join-code":
                        if (!IsSixDigits(key)) { res.StatusCode = 400; return; }
                        json = JsonUtility.ToJson(session.JoinCode(key, await ReadBody(req, deadline.Token).ConfigureAwait(false)));
                        break;
                    case "/approval":
                        json = JsonUtility.ToJson(session.Approval(key));
                        break;
                    case "/leave":
                        if (!session.Leave(key)) { res.StatusCode = 401; return; }
                        json = "{\"status\":\"disconnected\"}";
                        break;
                    case "/input":
                        json = session.Exchange(key, Parse(await ReadBody(req, deadline.Token).ConfigureAwait(false)));
                        if (json == null) { res.StatusCode = 401; return; }
                        break;
                    default:
                        res.StatusCode = 404;
                        return;
                }
                await Write(res, Utf8.GetBytes(json), "application/json").ConfigureAwait(false);
            }
            catch (Exception e) when (e is IOException or HttpListenerException or OperationCanceledException or ArgumentException or InvalidOperationException)
            {
                try { res.StatusCode = 400; }
                catch (InvalidOperationException) { }
            }
            finally
            {
                try { res.Close(); }
                finally { Interlocked.Decrement(ref inFlight); }
            }
        }

        private static bool IsSixDigits(string value)
        {
            foreach (char digit in value)
                if (digit < '0' || digit > '9') return false;
            return value.Length == 6;
        }

        private bool IsControllerRequest(HttpListenerRequest request)
        {
            var site = request.Headers["Sec-Fetch-Site"];
            if (!string.IsNullOrEmpty(site) && site != "same-origin") return false;

            var requestOrigin = request.Headers["Origin"];
            if (string.Equals(requestOrigin, origin, StringComparison.Ordinal)) return true;
            if (!string.IsNullOrEmpty(requestOrigin) && requestOrigin != "null") return false;

            // A cross-origin page cannot set this header without a CORS preflight.
            // The local server provides no CORS permissions. Bearer validation still applies.
            return request.Headers["X-DIB-Controller"] == "1";
        }

        private static MobileFrame Parse(string json)
        {
            try { return JsonUtility.FromJson<MobileFrame>(json); }
            catch (ArgumentException) { return null; }
        }

        private static async Task<string> ReadBody(HttpListenerRequest request, CancellationToken cancel)
        {
            var length = request.ContentLength64;
            if (length < 0 || length > MaxBody) throw new ArgumentException("Invalid message length.");
            var bytes = new byte[(int)length];
            for (int count = 0; count < bytes.Length;)
            {
                var read = await request.InputStream.ReadAsync(bytes, count, bytes.Length - count, cancel).ConfigureAwait(false);
                if (read == 0) throw new IOException("Incomplete message.");
                count += read;
            }
            return Utf8.GetString(bytes);
        }

        private static async Task Write(HttpListenerResponse response, byte[] bytes, string mime)
        {
            response.ContentType = mime;
            response.Headers["Cache-Control"] = "no-store";
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers["Referrer-Policy"] = "no-referrer";
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
        }

        public void Dispose()
        {
            stop.Cancel();
            listener.Close();
        }
    }
}

