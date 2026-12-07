using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;

namespace DeltaniumStore.Security
{
    /// <summary>
    /// The quantum-safe half of Central's signatures (ML-DSA-87, FIPS 204, context "deltanium/system v1"), checked next to
    /// the ECDSA one over the same network-scoped text: on Central's requests to this Store (X-Central-PQ-Signature), on
    /// the payment confirmation of a monthly contract (centralPqSignature) and on LedgerRows read from the chain.
    /// Central's ML-DSA key is pinned per network (env CENTRAL_DSA_PUBLIC_KEY overrides). From <see cref="RequiredSince"/>
    /// (env PQ_SYSTEM_REQUIRED_SINCE; PQ_SIGNATURE_CHECK=off|warn turns it off) Central's signatures need it.
    /// Same rule and keys as SystemPq on Central and the Blockers.
    /// </summary>
    public static class SystemPq
    {
        public const int PublicKeyBytes = 2592, SignatureBytes = 4627;
        public static readonly byte[] Context = Encoding.ASCII.GetBytes("deltanium/system v1");

        private static bool Testnet => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NETWORK_ID"));

        public static string DefaultRequiredSince => Testnet ? "2026-12-04T16:00:00Z" : "2026-12-08T12:00:00Z";

        public static DateTime? RequiredSince { get; set; } =
            DateTime.TryParse(Environment.GetEnvironmentVariable("PQ_SYSTEM_REQUIRED_SINCE") ?? DefaultRequiredSince, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t) ? t : null;

        public static string Mode => (Environment.GetEnvironmentVariable("PQ_SIGNATURE_CHECK") ?? "enforce").Trim().ToLowerInvariant();

        public static string? CentralDsa { get; set; } = Pinned("CENTRAL_DSA_PUBLIC_KEY", SystemKeys.CentralDsa(Testnet));

        private static string? Pinned(string env, string? fallback)
        {
            var v = Environment.GetEnvironmentVariable(env);
            v = string.IsNullOrWhiteSpace(v) ? fallback : v.Trim();
            return string.IsNullOrWhiteSpace(v) ? null : v;
        }

        public static bool Required(long unixSeconds) =>
            Mode == "enforce" && RequiredSince is { } since && unixSeconds >= new DateTimeOffset(since, TimeSpan.Zero).ToUnixTimeSeconds();

        /// <summary>Null when Central's ML-DSA signature over <paramref name="message"/> is valid or not needed yet.</summary>
        public static string? CheckCentral(string message, string? pqSignature, long unixSeconds)
        {
            if (!Required(unixSeconds)) return null;
            if (string.IsNullOrWhiteSpace(CentralDsa)) return "no ML-DSA key is pinned for Central";
            if (string.IsNullOrWhiteSpace(pqSignature)) return "Central's ML-DSA signature is missing";
            return Verify(CentralDsa, message, pqSignature) ? null : "Central's ML-DSA signature is not valid";
        }

        public static bool Verify(string? dsaBase64, string message, string? signatureBase64)
        {
            try
            {
                if (string.IsNullOrEmpty(dsaBase64) || string.IsNullOrEmpty(signatureBase64)) return false;
                var pk = Convert.FromBase64String(dsaBase64);
                var sig = Convert.FromBase64String(signatureBase64);
                if (pk.Length != PublicKeyBytes || sig.Length != SignatureBytes) return false;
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

        // ---- This Store's own ML-DSA key (signing): HKDF of its secp256k1 key, as on Central and the Blockers ----

        public static readonly byte[] RequestContext = Encoding.ASCII.GetBytes("deltanium/request v1");
        private static readonly byte[] Salt = Encoding.ASCII.GetBytes("deltanium/pq-system");
        private static readonly byte[] Info = Encoding.ASCII.GetBytes("ML-DSA-87 keygen v1");
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, MLDsaPrivateKeyParameters> Keys = new();

        private static MLDsaPrivateKeyParameters Key(NBitcoin.Key key) =>
            Keys.GetOrAdd(key.PubKey.ToHex(), _ => MLDsaPrivateKeyParameters.FromSeed(MLDsaParameters.ml_dsa_87,
                HKDF.DeriveKey(HashAlgorithmName.SHA256, key.ToBytes(), 32, Salt, Info)));

        /// <summary>This node's ML-DSA-87 public key (base64): what it binds on chain as its profile dsa.</summary>
        public static string PublicKey(NBitcoin.Key key) => Convert.ToBase64String(Key(key).GetPublicKey().GetEncoded());

        /// <summary>System-context signature (DLTP proof, version attestation, contract).</summary>
        public static string Sign(NBitcoin.Key key, string message) => SignWith(key, message, Context);

        /// <summary>Request-context signature (X-PQ-Signature on this node's requests), as a user signs.</summary>
        public static string SignRequest(NBitcoin.Key key, string message) => SignWith(key, message, RequestContext);

        private static string SignWith(NBitcoin.Key key, string message, byte[] context)
        {
            var m = Encoding.UTF8.GetBytes(NetworkScope.Scope(message));
            var s = new MLDsaSigner(MLDsaParameters.ml_dsa_87, deterministic: false);
            s.Init(true, new ParametersWithContext(Key(key), context));
            s.BlockUpdate(m, 0, m.Length);
            return Convert.ToBase64String(s.GenerateSignature());
        }

        public static string Hash(string? dsa) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((dsa ?? "").Trim()))).ToLowerInvariant();
    }
}
