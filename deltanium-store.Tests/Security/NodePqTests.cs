using System;
using System.Linq;
using System.Net.Http;
using DeltaniumStore.Security;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NBitcoin;
using Xunit;

namespace deltanium_store.Tests.Security
{
    /// <summary>The Store's own ML-DSA key: derived from its node key like Central's and the Blockers', system context for
    /// proofs, attestations and contracts, request context (a user's) for X-PQ-Signature.</summary>
    public class NodePqTests
    {
        private static readonly Key Fixed = new(Enumerable.Repeat((byte)1, 32).ToArray());

        [Theory]
        // Mainnet: the appsettings defaults are localhost, the real URL comes from CentralApiUrl.
        [InlineData("http://localhost:5002", "http://localhost:5002", "https://api.deltanium.com", "https://api.deltanium.com")]
        // Testnet: NodeRegistration:ApiUrl is set.
        [InlineData("https://testnet-api.deltanium.com", "http://localhost:5002", null, "https://testnet-api.deltanium.com")]
        // Local development: only localhost.
        [InlineData("http://localhost:5002", null, null, "http://localhost:5002")]
        public void Central_url_skips_the_localhost_defaults(string? registration, string? baseUrl, string? centralApiUrl, string expected)
        {
            var values = new System.Collections.Generic.Dictionary<string, string?>
            {
                ["NodeRegistration:ApiUrl"] = registration, ["CentralApi:BaseUrl"] = baseUrl, ["CentralApiUrl"] = centralApiUrl,
            };
            var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(values).Build();
            NodePqBindingService.CentralUrl(config).Should().Be(expected);
        }

        [Fact]
        public void The_key_is_the_one_every_service_derives_from_the_node_key()
        {
            // Same vector as the Blockers' NodePqTests: sha256 of the ML-DSA public key derived from 0x0101…01.
            SystemPq.Hash(SystemPq.PublicKey(Fixed)).Should().Be(NodePqVector.Hash);
        }

        [Fact]
        public void System_and_request_signatures_verify_only_in_their_own_context()
        {
            var dsa = SystemPq.PublicKey(Fixed);
            var sys = SystemPq.Sign(Fixed, "DLTP-ID|abc");
            SystemPq.Verify(dsa, "DLTP-ID|abc", sys).Should().BeTrue();
            UserPq.Verify(dsa, "DLTP-ID|abc", sys).Should().BeFalse();
            var req = SystemPq.SignRequest(Fixed, "POST/api/x1{}");
            UserPq.Verify(dsa, "POST/api/x1{}", req).Should().BeTrue();
            SystemPq.Verify(dsa, "POST/api/x1{}", req).Should().BeFalse();
        }

        [Fact]
        public void Node_requests_to_Central_carry_the_ML_DSA_half()
        {
            using var r = new HttpRequestMessage(HttpMethod.Post, "https://central.example/api/storedfile/children-ended");
            DeltaniumStore.Services.CentralApiService.SignAsNode(r, "{}", Fixed, DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
            var pq = r.Headers.GetValues("X-PQ-Signature").Single();
            var message = "POST/api/storedfile/children-ended1800000000" +
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData("{}"u8.ToArray())).ToLowerInvariant();
            UserPq.Verify(SystemPq.PublicKey(Fixed), message, pq).Should().BeTrue();
        }
    }

    internal static class NodePqVector
    {
        public const string Hash = "b94c6566b58428d1baf05621289e58d6725fdd30d3bf06ca8d51a8b41b3fcbf5";
    }
}
