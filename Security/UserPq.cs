using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;

namespace DeltaniumStore.Security
{
    /// <summary>
    /// Users' requests to a Store that change something (POST, PUT, PATCH, DELETE) need the ML-DSA-87 half of the
    /// user's signature (X-PQ-Signature, FIPS 204 context "deltanium/request v1", over the same network-scoped text as
    /// X-Signature) once the key has bound its ML-DSA key on chain (profile dsa, read from this Store's Blocker), from
    /// SystemPq.RequiredSince. Reads stay ECDSA-signed: a forged read gets ciphertext only. Same rule as Central.
    /// </summary>
    /// <summary>A key's ML-DSA binding on chain; [RetiredAt] (when not 0) is the signed time of its KeyRotation to [Successor].
    /// [RotatedFrom]: the key this one took over by a KeyRotation, if any (its items stay renewable by this key).</summary>
    public sealed record UserBinding(string Dsa, long BoundAt, long RetiredAt = 0, string? Successor = null, string? RotatedFrom = null);

    public static class UserPq
    {
        public static readonly byte[] Context = Encoding.ASCII.GetBytes("deltanium/request v1");
        private static readonly ConcurrentDictionary<string, (UserBinding? Binding, DateTime At)> Cache = new();
        private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(2);

        /// <summary>A key's binding (dsa, its signed time) or null; null result when the Blocker cannot be reached.
        /// Set at startup; tests set it directly.</summary>
        public static Func<string, Task<(bool Answered, UserBinding? Binding)>>? Lookup { get; set; }

        public static void ResetCache() => Cache.Clear();

        public static bool StateChanging(string method) =>
            !string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) && !string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(method, "OPTIONS", StringComparison.OrdinalIgnoreCase);

        /// <summary>Null when the request may go ahead; else why not. <paramref name="message"/> is the unscoped signed text.</summary>
        public static async Task<string?> CheckAsync(string publicKey, string method, string message, long timestamp, string? pqSignature)
        {
            if (!StateChanging(method)) return null;
            var binding = await GetAsync(publicKey);
            // Q5: a key that rotated away signs nothing after its rotation, whatever the date.
            if (binding is { RetiredAt: > 0 } gone && timestamp > gone.RetiredAt)
                return $"this key moved to a new key ({gone.Successor}) by a KeyRotation and can no longer sign";
            if (!SystemPq.Required(timestamp) || binding == null || binding.BoundAt > timestamp) return null;
            if (string.IsNullOrEmpty(pqSignature)) return "this key has bound an ML-DSA key: its requests need the ML-DSA signature too (X-PQ-Signature). Update the App.";
            return Verify(binding.Dsa, message, pqSignature) ? null : "the ML-DSA signature is not the bound key's over this request";
        }

        /// <summary>[publicKey] and the keys it took over by KeyRotations (newest first), as the chain has them: a
        /// successor renews and manages the items its old keys stored.</summary>
        public static async Task<System.Collections.Generic.List<string>> KeysOfAsync(string publicKey)
        {
            var keys = new System.Collections.Generic.List<string> { publicKey.Trim() };
            var k = publicKey;
            for (var i = 0; i < 16 && await GetAsync(k) is { RotatedFrom: { Length: > 0 } from } && !keys.Contains(from, StringComparer.OrdinalIgnoreCase); i++)
            {
                keys.Add(from);
                k = from;
            }
            return keys;
        }

        private static async Task<UserBinding?> GetAsync(string publicKey)
        {
            var k = publicKey.Trim().ToLowerInvariant();
            // A retirement is final; anything else is read again after [Fresh] (a key may rotate away).
            if (Cache.TryGetValue(k, out var hit) && (hit.Binding is { RetiredAt: > 0 } || DateTime.UtcNow - hit.At < Fresh)) return hit.Binding;
            if (Lookup == null) return hit.Binding;
            var (answered, binding) = await Lookup(k);
            if (!answered) return hit.Binding;
            Cache[k] = (binding, DateTime.UtcNow);
            return binding;
        }

        public static bool Verify(string dsaBase64, string message, string signatureBase64)
        {
            try
            {
                var pk = Convert.FromBase64String(dsaBase64);
                var sig = Convert.FromBase64String(signatureBase64);
                if (pk.Length != SystemPq.PublicKeyBytes || sig.Length != SystemPq.SignatureBytes) return false;
                var m = Encoding.UTF8.GetBytes(NetworkScope.Scope(message));
                var signer = new MLDsaSigner(MLDsaParameters.ml_dsa_87, deterministic: false);
                signer.Init(false, new ParametersWithContext(MLDsaPublicKeyParameters.FromEncoding(MLDsaParameters.ml_dsa_87, pk), Context));
                signer.BlockUpdate(m, 0, m.Length);
                return signer.VerifySignature(sig);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Reads bindings from the Blocker's social index (GET /api/social/profile/{pk}: dsa, dsaBoundAt).</summary>
        public static Func<string, Task<(bool, UserBinding?)>> FromBlocker(IHttpClientFactory http, string blockerApi) =>
            async pk =>
            {
                try
                {
                    using var res = await http.CreateClient().GetAsync($"{blockerApi.TrimEnd('/')}/api/social/profile/{Uri.EscapeDataString(pk)}");
                    if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return (true, null);
                    if (!res.IsSuccessStatusCode) return (false, null);
                    using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                    var r = doc.RootElement;
                    if (r.TryGetProperty("dsa", out var d) && d.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(d.GetString()) &&
                        r.TryGetProperty("dsaBoundAt", out var at) && at.TryGetInt64(out var boundAt))
                        return (true, new UserBinding(d.GetString()!, boundAt,
                            r.TryGetProperty("rotatedAt", out var ra) && ra.TryGetInt64(out var rotatedAt) ? rotatedAt : 0,
                            r.TryGetProperty("rotatedTo", out var to) && to.ValueKind == JsonValueKind.String ? to.GetString() : null,
                            r.TryGetProperty("rotatedFrom", out var from) && from.ValueKind == JsonValueKind.String ? from.GetString() : null));
                    return (true, null);
                }
                catch
                {
                    return (false, null);
                }
            };
    }
}
