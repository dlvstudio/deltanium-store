using System;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NBitcoin;

namespace DeltaniumStore.Security
{
    /// <summary>
    /// This Store's ML-DSA key (<see cref="SystemPq.PublicKey"/> of its node key), bound on chain like a user's. Once
    /// bound, its requests to Central carry X-PQ-Signature, and its DLTP proof, version attestations and contract
    /// signatures carry their ML-DSA half (system context). Same as the Blockers' NodePq.
    /// </summary>
    public static class NodePq
    {
        public const string ProofHeader = "X-Node-PQ-Proof";

        public static void AddRequestSignature(HttpRequestMessage request, Key key, string unscopedMessage) =>
            request.Headers.TryAddWithoutValidation("X-PQ-Signature", SystemPq.SignRequest(key, unscopedMessage));

        public static string BindWork(string publicKey, string dsa, int bits = 16)
        {
            var pk = new PubKey(publicKey).Compress().ToHex();
            var prefix = Encoding.UTF8.GetBytes(NetworkScope.Scope("deltanium/pq-bind v1\n" + pk + "\n" +
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dsa.Trim()))).ToLowerInvariant()) + "\n");
            for (long n = 0; ; n++)
            {
                var h = SHA256.HashData([.. prefix, .. Encoding.UTF8.GetBytes(n.ToString())]);
                var ok = true;
                for (var i = 0; i < bits && ok; i++) ok = (h[i / 8] & (0x80 >> (i % 8))) == 0;
                if (ok) return n.ToString();
            }
        }

        public static async Task<(bool Ok, string Detail)> BindAsync(HttpClient http, string centralBase, Key key, CancellationToken ct = default)
        {
            var pk = key.PubKey.Compress().ToHex();
            var dsa = SystemPq.PublicKey(key);
            var body = JsonSerializer.Serialize(new
            {
                id = Guid.NewGuid().ToString("N"), type = "ProfileUpdate", from = pk, fee = 0,
                data = new { profile = new { dsa } }
            });
            const string path = "/api/tx/submit";
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var message = "POST" + path + ts + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
            var b = centralBase.Trim().TrimEnd('/');
            if (b.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) b = b[..^4];
            using var req = new HttpRequestMessage(HttpMethod.Post, b + path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            req.Headers.TryAddWithoutValidation("X-User-PubKey", pk);
            req.Headers.TryAddWithoutValidation("X-Timestamp", ts);
            req.Headers.TryAddWithoutValidation("X-Signature",
                Convert.ToBase64String(key.Sign(new uint256(SHA256.HashData(Encoding.UTF8.GetBytes(NetworkScope.Scope(message))))).ToDER()));
            AddRequestSignature(req, key, message);
            req.Headers.TryAddWithoutValidation("X-PQ-Bind-Work", BindWork(pk, dsa));
            using var res = await http.SendAsync(req, ct);
            return (res.IsSuccessStatusCode, $"{(int)res.StatusCode} {await res.Content.ReadAsStringAsync(ct)}");
        }
    }

    /// <summary>Binds this Store's ML-DSA key on chain once (retried every 10 minutes until the Blocker shows it).</summary>
    public sealed class NodePqBindingService : BackgroundService
    {
        private readonly IHttpClientFactory _http;
        private readonly IConfiguration _config;
        private readonly ILogger<NodePqBindingService> _log;

        public NodePqBindingService(IHttpClientFactory http, IConfiguration config, ILogger<NodePqBindingService> log) =>
            (_http, _config, _log) = (http, config, log);

        /// <summary>Central's URL for node requests: the first configured one that is not localhost (the appsettings
        /// defaults are localhost; mainnet nodes set CentralApiUrl / CENTRAL_API_URL), else the first configured one.</summary>
        public static string? CentralUrl(IConfiguration config)
        {
            var all = new[] { config["CentralApiUrl"], config["CENTRAL_API_URL"], config["NodeRegistration:ApiUrl"], config["CentralApi:BaseUrl"] }
                .Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u!.Trim()).ToList();
            return all.FirstOrDefault(u => !Uri.TryCreate(u, UriKind.Absolute, out var x) || !x.IsLoopback) ?? all.FirstOrDefault();
        }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            Key? key;
            try { key = NodeKey.Load(); } catch (Exception ex) { _log.LogWarning("No node key for ML-DSA binding: {Error}", ex.Message); return; }
            if (key == null) return;
            var central = CentralUrl(_config);
            if (string.IsNullOrWhiteSpace(central)) { _log.LogWarning("No Central URL for the node ML-DSA binding"); return; }
            var dsa = SystemPq.PublicKey(key);
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    UserPq.ResetCache();
                    var bound = UserPq.Lookup == null ? null : (await UserPq.Lookup(key.PubKey.ToHex())).Item2;
                    if (bound?.Dsa == dsa) { _log.LogInformation("Store ML-DSA key bound on chain ({Hash})", SystemPq.Hash(dsa)); return; }
                    if (bound != null) { _log.LogError("This Store's key bound another ML-DSA key on chain; it cannot be replaced"); return; }
                    var (ok, detail) = await NodePq.BindAsync(_http.CreateClient(), central, key, ct);
                    _log.LogInformation("Store ML-DSA binding sent: {Ok} {Detail}", ok, detail.Length > 200 ? detail[..200] : detail);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogWarning("Store ML-DSA binding failed: {Error}", ex.Message);
                }
                await Task.Delay(TimeSpan.FromMinutes(10), ct);
            }
        }
    }
}
