using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DeltaniumStore.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DeltaniumStore.Services
{
    /// <summary>
    /// Deletes items nobody pays for any more, using the chain alone. Central books each item's term as a 0 D ledger
    /// row (term:*, with its deleteAfter) and publishes it in its LedgerRows txs; this Store reads them from its
    /// Blocker, checks Central's signature on every tx itself, and deletes an item it holds once the chain says its
    /// deleteAfter has passed. Items with no term on chain are never deleted.
    ///
    /// The item's other rows (one per reader) are those uploaded under its storage contract with this Store, when that
    /// contract covers this item alone; its blocks are the ones uploaded for those rows (the egress block map), plus
    /// the block list an old StorageTerm tx gave.
    ///
    /// Reactions and comments on a deleted post have terms of their own and are not deleted here: the Store reports
    /// them to Central, which stops renewing them, and their own term on chain then runs out.
    /// </summary>
    public class EndedStorageCleanupService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly IFileStorageService _files;
        private readonly StorageTermIndex _index;
        private readonly IConfiguration _config;
        private readonly ILogger<EndedStorageCleanupService> _log;
        private readonly IEgressTracker? _egress;
        private readonly IStorageContractService? _contracts;
        private readonly string? _nodeKey;
        private readonly TimeSpan _interval;
        private readonly bool _enabled;

        public EndedStorageCleanupService(IServiceProvider services, IFileStorageService files, StorageTermIndex index,
            IConfiguration config, ILogger<EndedStorageCleanupService> log, IEgressTracker? egress = null,
            IStorageContractService? contracts = null)
        {
            _egress = egress;
            _contracts = contracts;
            _nodeKey = string.IsNullOrWhiteSpace(config["NodeConfig:PublicKey"]) && services == null
                ? null // tests without a node identity
                : DeltaniumStore.Security.NodeKey.PublicKeyHex(config["NodeConfig:PublicKey"]);
            _services = services;
            _files = files;
            _index = index;
            _config = config;
            _log = log;
            _interval = TimeSpan.FromHours(Math.Max(0.1, config.GetValue("StorageNode:Cleanup:IntervalHours", 6.0)));
            _enabled = config.GetValue("StorageNode:Cleanup:Enabled", true);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_enabled) { _log.LogInformation("[Cleanup] Disabled"); return; }
            try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); } catch (OperationCanceledException) { return; }
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var key = await CentralRequestAuth.GetCentralKeyAsync(_config, _services.GetService<IHttpClientFactory>());
                    if (string.IsNullOrWhiteSpace(key))
                        _log.LogWarning("[Cleanup] Central public key unknown: chain terms cannot be checked, nothing deleted");
                    else
                    {
                        var r = await RunOnceAsync(_services.GetRequiredService<ILedgerRowsSource>(), key,
                            _services.GetRequiredService<ICentralApiService>(), DateTimeOffset.UtcNow.ToUnixTimeSeconds(), stoppingToken);
                        if (r.Read > 0 || r.Items > 0)
                            _log.LogInformation("[Cleanup] Chain: {Read} LedgerRows tx(s) read, {Rejected} rejected (bad signature); " +
                                "{Items} item(s) past their term: deleted {Entries} metadata row(s), {Blocks} block(s); {Reported} reaction(s)/comment(s) reported",
                                r.Read, r.Rejected, r.Items, r.Entries, r.Blocks, r.Reported);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError("[Cleanup] Pass failed: {Error}", ex.Message);
                }
                try { await Task.Delay(_interval, stoppingToken); } catch (OperationCanceledException) { return; }
            }
        }

        public record PassResult(int Read, int Rejected, int Items, int Entries, int Blocks, int Reported);

        /// <summary>One pass: read new terms from the chain, then delete what they say has run out.</summary>
        public async Task<PassResult> RunOnceAsync(ILedgerRowsSource chain, string centralPublicKey, ICentralApiService central,
            long nowUnix, CancellationToken ct = default)
        {
            var sync = await _index.SyncAsync(chain, centralPublicKey);
            int entries = 0, blocks = 0, reported = 0;
            var due = _index.Due(nowUnix);
            // Items paid directly, month by month: due once the last month this Store signed for, plus the grace
            // period and the keep days, has passed (no newer month was paid).
            foreach (var fileId in await MonthlyDueAsync(nowUnix))
                if (!due.Exists(d => d.FileId == fileId)) due.Add((fileId, new StorageTermIndex.Term { Status = "unpaid" }));
            foreach (var (fileId, term) in due)
            {
                ct.ThrowIfCancellationRequested();
                var rows = await RowsOfItemAsync(fileId);
                var blockIds = new HashSet<string>(term.Blocks ?? new(), StringComparer.Ordinal);
                if (_egress != null) blockIds.UnionWith(_egress.BlocksOf(rows.Append(fileId)));
                var d = await _files.DeleteEndedItemAsync(fileId, blockIds, rows);
                entries += d.Entries;
                blocks += d.Blocks;
                if (d.ChildFileIds.Count > 0)
                {
                    await central.ReportChildrenEndedAsync(fileId, d.ChildFileIds);
                    reported += d.ChildFileIds.Count;
                }
                _index.MarkDeleted(fileId);
            }
            return new PassResult(sync?.Read ?? 0, sync?.Rejected ?? 0, due.Count, entries, blocks, reported);
        }

        private async Task<List<string>> MonthlyDueAsync(long nowUnix)
        {
            if (_contracts == null || string.IsNullOrWhiteSpace(_nodeKey)) return new();
            var keep = (long)(_config.GetValue("StorageNode:Billing:GraceDays", 30.0) + _config.GetValue("StorageNode:Billing:DeleteAfterDays", 7.0)) * 86400;
            return (await _contracts.ListMonthlyContractsAsync(_nodeKey))
                .GroupBy(c => c.FileIds[0])
                .Where(g => g.Max(c => c.EndDateUnix!.Value) + keep <= nowUnix && _index.Get(g.Key)?.Deleted != true)
                .Select(g => g.Key)
                .ToList();
        }

        /// <summary>
        /// The item's reader rows on this Store: rows uploaded under the same storage contract as the item's own row,
        /// when that contract names this item alone (an old shared contract, e.g. a chat bundle, is never followed).
        /// </summary>
        private async Task<List<string>> RowsOfItemAsync(string fileId)
        {
            if (_contracts == null) return new();
            var own = (await _files.GetAllMetadataForFileAsync(fileId)).FirstOrDefault(m => !string.IsNullOrEmpty(m.ContractId));
            if (own?.ContractId == null) return new();
            var contract = await _contracts.GetContractAsync(own.ContractId);
            if (contract == null) return new();
            // A monthly contract names the item and its readers' rows itself.
            if (contract.IsMonthly && contract.FileIds[0] == fileId) return contract.FileIds.Skip(1).Distinct().ToList();
            if (contract.FileIds.Count != 1 || contract.FileIds[0] != fileId) return new();
            return (await _files.ListMetadataByContractAsync(own.ContractId)).Select(m => m.FileId).Where(id => id != fileId).Distinct().ToList();
        }
    }
}
