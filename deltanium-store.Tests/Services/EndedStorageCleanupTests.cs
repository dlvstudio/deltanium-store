using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using DeltaniumStore;
using DeltaniumStore.Models;
using DeltaniumStore.Security;
using DeltaniumStore.Services;
using deltanium_store.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NBitcoin;
using Xunit;

namespace deltanium_store.Tests.Services
{
    public class EndedStorageCleanupTests : System.IDisposable
    {
        private readonly TestFileHelper _dir = new();
        private readonly FileStorageService _files;
        private readonly StorageTermIndex _index;
        private readonly Key _central = new();
        private string CentralPub => _central.PubKey.ToHex();
        private readonly Mock<ICentralApiService> _centralApi = new();

        public EndedStorageCleanupTests()
        {
            _files = new FileStorageService(_dir.TempDirectory);
            _index = new StorageTermIndex(_dir.TempDirectory);
            _egress = new EgressTracker(_dir.TempDirectory);
        }

        public void Dispose() => _dir.Dispose();

        private class FakeChain : ILedgerRowsSource
        {
            public List<LedgerRowsTx> Txs { get; } = new();
            public bool Down { get; set; }
            public Task<List<LedgerRowsTx>?> FetchAsync(long afterHeight, int limit) =>
                Task.FromResult(Down ? null : Txs.Where(t => t.BlockHeight > afterHeight).OrderBy(t => t.BlockHeight).Take(limit).ToList());
        }

        private LedgerRowsTx Tx(Key signer, long seq, long height, params object[] rows)
        {
            var json = JsonSerializer.Serialize(rows);
            var id = $"lr-{seq:D12}-0000";
            var payload = StorageTermIndex.SignPayload(id, 1_800_000_000 + height, seq, 0, 1, json);
            var sig = System.Convert.ToBase64String(signer.Sign(new uint256(SHA256.HashData(Encoding.UTF8.GetBytes(NetworkScope.Scope(payload))))).ToDER());
            return new LedgerRowsTx(id, signer.PubKey.ToHex(), 1_800_000_000 + height, sig, height, seq, 0, 1, json);
        }

        /// <summary>A term row as Central books it (0 D, to the item's escrow).</summary>
        private static object Term(string fileId, string status, long deleteAfter) => new
        {
            id = System.Guid.NewGuid().ToString("N"), from = (string?)null, to = "escrow:" + fileId, amount = "0.0000000000",
            kind = "term:" + status, refId = $"{fileId}:{deleteAfter}", at = "2026-11-28T00:00:00.000000Z",
        };

        private static object Money(string fileId) => new
        {
            id = System.Guid.NewGuid().ToString("N"), from = "alice", to = "escrow:" + fileId, amount = "0.1000000000",
            kind = "escrow:fund", refId = fileId, at = "2026-11-28T00:00:00.000000Z",
        };

        private async Task Entry(string fileId, string firstBlockId, string? parent = null, string? contractId = null)
        {
            var m = TestDataBuilder.CreateFileMetadata();
            m.FileId = fileId;
            m.FirstBlockId = firstBlockId;
            m.ParentFileId = parent;
            m.ContractId = contractId;
            await _files.StoreFileMetadataAsync(m);
            await _files.StoreBlockAsync(new MemoryStream(new byte[] { 1, 2, 3 }), firstBlockId, 0);
            _egress.MapBlock(firstBlockId, fileId);
        }

        private bool BlockOnDisk(string id) => File.Exists(Path.Combine(_dir.TempDirectory, "block_data", id + ".data"));

        private readonly EgressTracker _egress;
        private readonly Mock<IStorageContractService> _contracts = new();

        private void Contract(string id, params string[] fileIds) =>
            _contracts.Setup(c => c.GetContractAsync(id)).ReturnsAsync(new StorageContract { ContractId = id, FileIds = fileIds.ToList() });

        private EndedStorageCleanupService Service() => new(null!, _files, _index, new ConfigurationBuilder().Build(),
            NullLogger<EndedStorageCleanupService>.Instance, _egress, _contracts.Object);

        [Fact]
        public async Task Items_are_deleted_when_the_chain_says_their_term_ran_out_and_not_before()
        {
            // The post on this Store: its own row, a follower's row (same contract), a content block, a like on it.
            await Entry("post", "post-b0-me", contractId: "c1");
            await Entry("post-f1", "post-b0-f1", contractId: "c1");
            await _files.StoreBlockAsync(new MemoryStream(new byte[] { 9 }), "post-c1", 1);
            _egress.MapBlock("post-c1", "post");
            Contract("c1", "post");
            await Entry("like-bob", "like-b0", parent: "post", contractId: "c2");
            await Entry("kept", "kept-b0", contractId: "c3");
            var chain = new FakeChain();
            // Paid (with its money row), renewed, then ended at 2000.
            chain.Txs.Add(Tx(_central, 1, 1, Money("post"), Term("post", "active", 1000), Term("kept", "active", 5000)));
            chain.Txs.Add(Tx(_central, 2, 2, Term("post", "active", 1500)));
            chain.Txs.Add(Tx(_central, 3, 3, Term("post", "ended", 2000)));
            var svc = Service();

            var early = await svc.RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: 1999);
            early.Read.Should().Be(3);
            early.Items.Should().Be(0);
            (await _files.FileExistsAsync("post")).Should().BeTrue();

            var due = await svc.RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: 2000);
            due.Should().Be(new EndedStorageCleanupService.PassResult(0, 0, 1, 2, 3, 1));
            (await _files.FileExistsAsync("post")).Should().BeFalse();
            (await _files.FileExistsAsync("post-f1")).Should().BeFalse();
            BlockOnDisk("post-c1").Should().BeFalse();
            (await _files.FileExistsAsync("like-bob")).Should().BeTrue();   // own term: reported, not deleted
            (await _files.FileExistsAsync("kept")).Should().BeTrue();
            _centralApi.Verify(c => c.ReportChildrenEndedAsync("post", It.IsAny<IReadOnlyCollection<string>>()), Times.Once);

            (await svc.RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: 3000)).Items.Should().Be(0); // once only
        }

        [Fact]
        public async Task A_contract_shared_by_several_items_never_pulls_in_the_others()
        {
            await Entry("msg1", "msg1-b0", contractId: "bundle");
            await Entry("msg2", "msg2-b0", contractId: "bundle");
            Contract("bundle", "msg1", "msg2");
            var chain = new FakeChain();
            chain.Txs.Add(Tx(_central, 1, 1, Term("msg1", "ended", 10)));

            (await Service().RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: 100)).Items.Should().Be(1);
            (await _files.FileExistsAsync("msg1")).Should().BeFalse();
            (await _files.FileExistsAsync("msg2")).Should().BeTrue();
            BlockOnDisk("msg2-b0").Should().BeTrue();
        }

        [Fact]
        public async Task Terms_not_signed_by_Central_are_ignored()
        {
            await Entry("victim", "victim-b0");
            var chain = new FakeChain();
            chain.Txs.Add(Tx(new Key(), 1, 1, Term("victim", "ended", 10)));
            var forgedFrom = Tx(new Key(), 2, 2, Term("victim", "ended", 10));
            chain.Txs.Add(forgedFrom with { From = CentralPub });
            var tampered = Tx(_central, 3, 3, Term("other", "active", 10));
            chain.Txs.Add(tampered with { Rows = JsonSerializer.Serialize(new[] { Term("victim", "ended", 10) }) });

            var r = await Service().RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: 100);
            r.Rejected.Should().Be(3);
            r.Items.Should().Be(0);
            (await _files.FileExistsAsync("victim")).Should().BeTrue();
        }

        [Fact]
        public async Task Nothing_is_deleted_without_a_term_on_chain_or_when_the_chain_is_unreachable()
        {
            await Entry("legacy", "legacy-b0");
            var chain = new FakeChain { Down = true };
            (await Service().RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: long.MaxValue / 2)).Items.Should().Be(0);
            chain.Down = false;
            chain.Txs.Add(Tx(_central, 1, 1, Money("legacy"))); // money rows alone are not terms
            (await Service().RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: long.MaxValue / 2)).Items.Should().Be(0);
            (await _files.FileExistsAsync("legacy")).Should().BeTrue();
        }

        [Fact]
        public async Task The_index_survives_a_restart_and_keeps_old_StorageTerm_block_lists()
        {
            File.WriteAllText(Path.Combine(_dir.TempDirectory, "storage_terms.json"),
                "{\"AfterHeight\":20,\"Items\":{\"a\":{\"status\":\"active\",\"paidUntil\":1,\"deleteAfter\":5,\"blocks\":[\"a-b0\"],\"height\":3,\"ts\":1,\"deleted\":false}}}");
            var index = new StorageTermIndex(_dir.TempDirectory);
            index.Due(100).Should().BeEmpty();                 // an old term alone deletes nothing
            var chain = new FakeChain();
            chain.Txs.Add(Tx(_central, 1, 4, Term("a", "active", 50)));
            await index.SyncAsync(chain, CentralPub);
            var reopened = new StorageTermIndex(_dir.TempDirectory);
            reopened.AfterHeight.Should().Be(4);
            reopened.Get("a")!.Blocks.Should().Equal("a-b0");
            reopened.Get("a")!.DeleteAfter.Should().Be(50);
            reopened.Due(100).Select(d => d.FileId).Should().Equal("a");
        }

        [Fact]
        public async Task An_item_paid_month_by_month_is_deleted_only_after_its_last_month_plus_grace()
        {
            var node = new Key().PubKey.ToHex();
            await Entry("img", "img-b0", contractId: "m1");
            await Entry("img-f1", "img-b0-f1", contractId: "m1");
            Contract("m1", "img");
            await Entry("paid", "paid-b0", contractId: "p1");
            const long day = 86400, start = 1_800_000_000;
            StorageContract Month(string id, string fileId, long from) => new()
            {
                ContractId = id, ContractType = "TimeFixed", StorageNodePublicKey = node, AppPublicKey = "alice",
                StartDateUnix = from, EndDateUnix = from + 30 * day, FileIds = new() { fileId }, Status = "Active",
            };
            _contracts.Setup(c => c.ListMonthlyContractsAsync(node, null)).ReturnsAsync(new List<StorageContract>
            {
                Month("m1", "img", start), Month("m2", "img", start + 30 * day),  // two months paid, then nothing
                Month("p1", "paid", start + 60 * day),                            // paid further
            });
            var svc = new EndedStorageCleanupService(null!, _files, _index,
                new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["NodeConfig:PublicKey"] = node }).Build(),
                NullLogger<EndedStorageCleanupService>.Instance, _egress, _contracts.Object);
            var chain = new FakeChain();
            var lastPaid = start + 60 * day;

            (await svc.RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: lastPaid + 36 * day)).Items.Should().Be(0); // in grace
            var r = await svc.RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: lastPaid + 37 * day);
            r.Items.Should().Be(1);
            (await _files.FileExistsAsync("img")).Should().BeFalse();
            (await _files.FileExistsAsync("img-f1")).Should().BeFalse();  // the follower's row of the same item
            (await _files.FileExistsAsync("paid")).Should().BeTrue();
            (await svc.RunOnceAsync(chain, CentralPub, _centralApi.Object, nowUnix: lastPaid + 40 * day)).Items.Should().Be(0); // once
        }
    }
}
