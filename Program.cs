using System;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using System.Collections.Generic;

namespace QuickSheetSsl
{
    class Program
    {
        static readonly Dictionary<string, (DateTime fetched, string[] lines)> Cache = new();
        static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);
        static readonly object CacheLock = new();

        static void Main()
        {
            var reg = new JsonObject
            {
                ["type"] = "register",
                ["name"] = "quicksheet-ssl",
                ["prefix"] = "ssl:",
                ["description"] = "SSL certificate expiry checker",
                ["version"] = "1.0.0"
            };
            Console.WriteLine(reg.ToJsonString());

            string? line;
            while ((line = Console.ReadLine()) != null)
            {
                line = line.Trim();
                if (string.IsNullOrEmpty(line)) continue;
                try
                {
                    var msg = JsonNode.Parse(line);
                    if (msg == null) continue;
                    var type = msg["type"]?.GetValue<string>();

                    if (type == "activate")
                    {
                        var id = msg["id"]?.GetValue<string>() ?? "";
                        var cellValue = msg["value"]?.GetValue<string>() ?? "";
                        var anchor = msg["anchor"];
                        int anchorRow = anchor?["row"]?.GetValue<int>() ?? 0;
                        int anchorCol = anchor?["col"]?.GetValue<int>() ?? 0;

                        var host = cellValue.Trim();
                        if (host.StartsWith("ssl:", StringComparison.OrdinalIgnoreCase))
                            host = host.Substring(4).Trim();
                        if (string.IsNullOrWhiteSpace(host))
                        {
                            WriteResult(id, new[] { "Usage: ssl: example.com  or  ssl: example.com:8443" });
                            continue;
                        }

                        int port = 443;
                        if (host.Contains(':'))
                        {
                            var parts = host.Split(':', 2);
                            host = parts[0];
                            if (!int.TryParse(parts[1], out port)) port = 443;
                        }

                        string[] lines = GetCert(host, port);
                        WriteResult(id, lines);
                    }
                }
                catch { }
            }
        }

        static string[] GetCert(string host, int port)
        {
            string cacheKey = $"{host}:{port}";
            lock (CacheLock)
            {
                if (Cache.TryGetValue(cacheKey, out var entry) && DateTime.UtcNow - entry.fetched < CacheTtl)
                    return entry.lines;
            }

            string[] result;
            try
            {
                using var tcp = new TcpClient();
                tcp.Connect(host, port);

                X509Certificate2? cert2 = null;
                using var ssl = new SslStream(tcp.GetStream(), false, (_, cert, _, _) =>
                {
                    if (cert != null)
                        cert2 = X509CertificateLoader.LoadCertificate(cert.Export(X509ContentType.Cert));
                    return true;
                });
                ssl.AuthenticateAsClient(host);

                if (cert2 == null)
                {
                    result = new[] { "🔴 No certificate received" };
                }
                else
                {
                    var expiry = cert2.NotAfter;
                    var now = DateTime.Now;
                    var daysLeft = (int)(expiry - now).TotalDays;

                    string status = daysLeft < 0   ? "🔴 EXPIRED" :
                                    daysLeft < 7   ? "🔴 CRITICAL" :
                                    daysLeft < 30  ? "🟡 EXPIRING SOON" :
                                                     "🟢 Valid";

                    var subject = cert2.GetNameInfo(X509NameType.SimpleName, false);
                    var issuer  = cert2.GetNameInfo(X509NameType.SimpleName, true);

                    result = new[]
                    {
                        $"Host:      {host}:{port}",
                        $"Status:    {status}",
                        $"Expires:   {expiry:yyyy-MM-dd} ({daysLeft} days left)",
                        $"Subject:   {subject}",
                        $"Issuer:    {issuer}",
                        $"Not Before: {cert2.NotBefore:yyyy-MM-dd}",
                        $"Serial:    {cert2.SerialNumber}",
                    };
                }
            }
            catch (Exception ex)
            {
                result = new[] { $"🔴 Error: {ex.Message}" };
            }

            lock (CacheLock)
            {
                Cache[cacheKey] = (DateTime.UtcNow, result);
            }
            return result;
        }

        static void WriteResult(string id, string[] lines)
        {
            var cells = new JsonArray();
            for (int i = 0; i < lines.Length; i++)
                cells.Add(new JsonObject { ["r"] = i, ["c"] = 0, ["v"] = lines[i] });
            Console.WriteLine(new JsonObject { ["type"] = "write", ["id"] = id, ["cells"] = cells }.ToJsonString());
        }
    }
}
