using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using DeltaniumStore;
using DeltaniumStore.Security;
using DeltaniumStore.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using NBitcoin;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Xunit;

namespace DeltaniumStore.Tests
{
    internal static class TestSetup
    {
        /// <summary>Tests sign as Central with ECDSA only; the network's system PQ date must not change what they check.</summary>
        [ModuleInitializer]
        internal static void Init() => SystemPq.RequiredSince = null;
    }

    /// <summary>Tests that change SystemPq's static settings run alone.</summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class SystemPqStatic { public const string Name = "SystemPqStatic"; }

    /// <summary>From SystemPq.RequiredSince, Central's signatures that a Store acts on need their ML-DSA half too.</summary>
    [Collection(SystemPqStatic.Name)]
    public sealed class SystemPqTests : IDisposable
    {
        private readonly Key _central = new();
        private readonly string? _oldDsa = SystemPq.CentralDsa;

        public SystemPqTests()
        {
            CentralRequestAuth.CentralKeyOverride = _central.PubKey.ToHex();
            SystemPq.CentralDsa = Dsa(_central);
            SystemPq.RequiredSince = DateTime.UtcNow.AddMinutes(-1);
        }

        public void Dispose()
        {
            CentralRequestAuth.CentralKeyOverride = null;
            SystemPq.CentralDsa = _oldDsa;
            SystemPq.RequiredSince = null;
        }

        // Central's derivation (SystemPq on Central): ξ = HKDF-SHA256(private key, "deltanium/pq-system", "ML-DSA-87 keygen v1").
        private static MLDsaPrivateKeyParameters Sk(Key k) => MLDsaPrivateKeyParameters.FromSeed(MLDsaParameters.ml_dsa_87,
            HKDF.DeriveKey(HashAlgorithmName.SHA256, k.ToBytes(), 32, Encoding.ASCII.GetBytes("deltanium/pq-system"), Encoding.ASCII.GetBytes("ML-DSA-87 keygen v1")));

        private static string Dsa(Key k) => Convert.ToBase64String(Sk(k).GetPublicKey().GetEncoded());

        private static string PqSign(Key k, string message)
        {
            var m = Encoding.UTF8.GetBytes(NetworkScope.Scope(message));
            var s = new MLDsaSigner(MLDsaParameters.ml_dsa_87, deterministic: false);
            s.Init(true, new ParametersWithContext(Sk(k), Encoding.ASCII.GetBytes("deltanium/system v1")));
            s.BlockUpdate(m, 0, m.Length);
            return Convert.ToBase64String(s.GenerateSignature());
        }

        private static string Ecdsa(Key k, string message) =>
            Convert.ToBase64String(k.Sign(new uint256(SHA256.HashData(Encoding.UTF8.GetBytes(NetworkScope.Scope(message))))).ToDER());

        private DefaultHttpContext Request(string body, Key? pqSigner)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Method = "POST";
            ctx.Request.Host = new HostString("store-a.example");
            ctx.Request.Path = "/api/proof/challenge";
            ctx.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            var t = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
            var msg = CentralRequestAuth.BuildMessage("POST", "store-a.example", "/api/proof/challenge", t, hash);
            ctx.Request.Headers[CentralRequestAuth.TimestampHeader] = t;
            ctx.Request.Headers[CentralRequestAuth.SignatureHeader] = Ecdsa(_central, msg);
            if (pqSigner != null) ctx.Request.Headers[CentralRequestAuth.PqSignatureHeader] = PqSign(pqSigner, msg);
            return ctx;
        }

        private static readonly IConfiguration NoConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();

        [Fact]
        public async Task Centrals_requests_need_its_ML_DSA_signature_once_required()
        {
            (await CentralRequestAuth.AuthenticateAsync(Request("{\"n\":\"" + Guid.NewGuid() + "\"}", _central), NoConfig, null)).Ok.Should().BeTrue();
            var (ok, err) = await CentralRequestAuth.AuthenticateAsync(Request("{\"n\":\"" + Guid.NewGuid() + "\"}", null), NoConfig, null);
            ok.Should().BeFalse();
            err.Should().Contain("ML-DSA");
            (await CentralRequestAuth.AuthenticateAsync(Request("{\"n\":\"" + Guid.NewGuid() + "\"}", new Key()), NoConfig, null)).Ok.Should().BeFalse();
            SystemPq.RequiredSince = null;
            (await CentralRequestAuth.AuthenticateAsync(Request("{\"n\":\"" + Guid.NewGuid() + "\"}", null), NoConfig, null)).Ok.Should().BeTrue();
        }

        [Fact]
        public void Ledger_rows_from_the_chain_count_only_with_Centrals_ML_DSA_signature_once_required()
        {
            const string rows = "[{\"id\":\"r1\"}]";
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var payload = StorageTermIndex.SignPayload("lr-1", ts, 1, 0, 1, rows);
            var tx = new LedgerRowsTx("lr-1", _central.PubKey.ToHex(), ts, Ecdsa(_central, payload), 5, 1, 0, 1, rows, PqSign(_central, payload));
            StorageTermIndex.IsAuthentic(tx, _central.PubKey.ToHex()).Should().BeTrue();
            StorageTermIndex.IsAuthentic(tx with { PqSignature = null }, _central.PubKey.ToHex()).Should().BeFalse();
            StorageTermIndex.IsAuthentic(tx with { PqSignature = PqSign(new Key(), payload) }, _central.PubKey.ToHex()).Should().BeFalse();
            // Rows Central published before the date stay valid without it.
            var old = ts - 3600;
            var oldPayload = StorageTermIndex.SignPayload("lr-0", old, 1, 0, 1, rows);
            StorageTermIndex.IsAuthentic(new LedgerRowsTx("lr-0", _central.PubKey.ToHex(), old, Ecdsa(_central, oldPayload), 4, 1, 0, 1, rows),
                _central.PubKey.ToHex()).Should().BeTrue();
        }

        [Fact]
        public async Task A_bound_users_requests_that_change_something_need_its_ML_DSA_signature()
        {
            var user = new Key();
            var pk = user.PubKey.ToHex();
            var xi = new byte[32]; RandomNumberGenerator.Fill(xi);
            var sk = MLDsaPrivateKeyParameters.FromSeed(MLDsaParameters.ml_dsa_87, xi);
            var dsa = Convert.ToBase64String(sk.GetPublicKey().GetEncoded());
            string Sign(string message)
            {
                var m = Encoding.UTF8.GetBytes(NetworkScope.Scope(message));
                var s = new MLDsaSigner(MLDsaParameters.ml_dsa_87, deterministic: false);
                s.Init(true, new ParametersWithContext(sk, Encoding.ASCII.GetBytes("deltanium/request v1")));
                s.BlockUpdate(m, 0, m.Length);
                return Convert.ToBase64String(s.GenerateSignature());
            }
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var oldLookup = UserPq.Lookup;
            try
            {
                UserPq.ResetCache();
                UserBinding? bound = null;
                UserPq.Lookup = _ => Task.FromResult<(bool, UserBinding?)>((true, bound));
                const string msg = "POST/api/storage/contracts/create1800000000abc=";
                (await UserPq.CheckAsync(pk, "POST", msg, now, null)).Should().BeNull();      // bound nothing

                UserPq.ResetCache();
                bound = new UserBinding(dsa, now - 60);
                (await UserPq.CheckAsync(pk, "POST", msg, now, null)).Should().Contain("X-PQ-Signature");
                (await UserPq.CheckAsync(pk, "DELETE", msg, now, Sign(msg + "x"))).Should().Contain("not the bound key");
                (await UserPq.CheckAsync(pk, "POST", msg, now, Sign(msg))).Should().BeNull();
                (await UserPq.CheckAsync(pk, "GET", msg, now, null)).Should().BeNull();        // reads stay ECDSA
                (await UserPq.CheckAsync(pk, "POST", msg, now - 120, null)).Should().BeNull(); // signed before the binding
                SystemPq.RequiredSince = null;
                (await UserPq.CheckAsync(pk, "POST", msg, now, null)).Should().BeNull();

                // Q5: after its KeyRotation the old key signs nothing here, whatever the date; reads still go.
                UserPq.ResetCache();
                bound = new UserBinding(dsa, now - 60, RetiredAt: now - 10, Successor: "02ab");
                (await UserPq.CheckAsync(pk, "POST", msg, now, Sign(msg))).Should().Contain("KeyRotation");
                (await UserPq.CheckAsync(pk, "POST", msg, now - 10, Sign(msg))).Should().BeNull();
                (await UserPq.CheckAsync(pk, "GET", msg, now, null)).Should().BeNull();

                // A successor also manages the items of the keys it took over (newest first).
                UserPq.ResetCache();
                UserPq.Lookup = k => Task.FromResult<(bool, UserBinding?)>((true, k switch
                {
                    "n" => new UserBinding(dsa, now, RotatedFrom: "o"),
                    "o" => new UserBinding(dsa, now - 99, RetiredAt: now, Successor: "n", RotatedFrom: "older"),
                    "older" => new UserBinding(dsa, now - 999, RetiredAt: now - 99, Successor: "o"),
                    _ => null
                }));
                (await UserPq.KeysOfAsync("n")).Should().Equal("n", "o", "older");
                (await UserPq.KeysOfAsync("x")).Should().Equal("x");
            }
            finally
            {
                UserPq.Lookup = oldLookup;
                UserPq.ResetCache();
            }
        }

        [Fact]
        public void The_store_checks_the_same_ML_DSA_key_Central_and_the_Blockers_derive()
        {
            // Same vector as SystemPqTests on Central and the Blocker (private key 1).
            var one = new Key(Convert.FromHexString("0000000000000000000000000000000000000000000000000000000000000001"));
            SystemPq.Hash(Dsa(one)).Should().Be("e9ebae6652e95ff43ea36cb456a0e917322c776df38814be18957085e9f9b774");
        }
    }
}
