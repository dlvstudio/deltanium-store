using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DeltaniumStore.Security;
using Microsoft.Extensions.Configuration;

namespace DeltaniumStore.Services
{
    /// <summary>One LedgerRows tx (one part of one anchored ledger window) as the chain returns it.</summary>
    public record LedgerRowsTx(string Id, string From, long Timestamp, string Signature, long BlockHeight,
        long AnchorSeq, int Part, int Parts, string Rows, string? PqSignature = null);

    /// <summary>Reads confirmed LedgerRows txs from a Blocker (oldest first, above a height).</summary>
    public interface ILedgerRowsSource
    {
        /// <summary>Null when the Blocker cannot be reached.</summary>
        Task<List<LedgerRowsTx>?> FetchAsync(long afterHeight, int limit);
    }

    public class BlockerLedgerRowsSource : ILedgerRowsSource
    {
        private readonly HttpClient _http;
        private readonly string _blockerApi;

        public BlockerLedgerRowsSource(HttpClient http, IConfiguration config)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(30);
            _blockerApi = (config["Blockchain:BlockerApi"] ?? "http://localhost:5003").TrimEnd('/');
        }

        public async Task<List<LedgerRowsTx>?> FetchAsync(long afterHeight, int limit)
        {
            try
            {
                using var doc = JsonDocument.Parse(await _http.GetStringAsync(
                    $"{_blockerApi}/api/explorer/ledger-rows?afterHeight={afterHeight}&limit={limit}"));
                var list = new List<LedgerRowsTx>();
                if (!doc.RootElement.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return list;
                foreach (var it in items.EnumerateArray())
                {
                    string S(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
                    long L(JsonElement e, string n) =>
                        e.TryGetProperty(n, out var v) && (v.ValueKind == JsonValueKind.Number ? v.TryGetInt64(out var x) : long.TryParse(v.GetString(), out x)) ? x : 0;
                    if (!it.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.Object) continue;
                    list.Add(new LedgerRowsTx(S(it, "id"), S(it, "from"), L(it, "timestamp"), S(it, "signature"), L(it, "blockHeight"),
                        L(d, "anchorSeq"), (int)L(d, "part"), (int)L(d, "parts"), S(d, "rows"),
                        S(it, "pqSignature") is { Length: > 0 } pq ? pq : null));
                }
                return list;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[StorageTerms] Blocker unreachable: {ex.Message}");
                return null;
            }
        }
    }

    /// <summary>
    /// What the chain says about each stored item: from when it may be deleted. Central books each change of an item's
    /// term as a 0 D ledger row (<c>kind = "term:{status}"</c>, <c>refId = "{fileId}:{deleteAfter}"</c>) and publishes
    /// it in its LedgerRows txs; this index is built only from LedgerRows txs whose Central signature this Store
    /// checked itself, nothing is taken from Central's API. Persisted in &lt;storage&gt;/ledger_terms.json with the
    /// last block height read.
    ///
    /// Until 2026-11-28 terms came as StorageTerm txs, which also listed each item's block ids. Those lists (and the
    /// items already deleted) are carried over once from the old storage_terms.json, because blocks stored before
    /// then are not linked to their item any other way.
    /// </summary>
    public class StorageTermIndex
    {
        public class Term
        {
            [JsonPropertyName("status")] public string Status { get; set; } = "";
            [JsonPropertyName("deleteAfter")] public long DeleteAfter { get; set; }
            [JsonPropertyName("blocks")] public List<string>? Blocks { get; set; }
            [JsonPropertyName("height")] public long Height { get; set; }
            [JsonPropertyName("deleted")] public bool Deleted { get; set; }
        }

        private class State
        {
            public long AfterHeight { get; set; } = -1;
            public Dictionary<string, Term> Items { get; set; } = new();
        }

        private sealed record Row(
            [property: JsonPropertyName("kind")] string? Kind,
            [property: JsonPropertyName("refId")] string? RefId);

        private const string KindPrefix = "term:";
        private readonly string _path;
        private readonly object _gate = new();
        private State _state;

        public StorageTermIndex(string storageBasePath)
        {
            _path = Path.Combine(storageBasePath, "ledger_terms.json");
            _state = Load(Path.Combine(storageBasePath, "storage_terms.json"));
        }

        public long AfterHeight { get { lock (_gate) return _state.AfterHeight; } }

        public Term? Get(string fileId) { lock (_gate) return _state.Items.TryGetValue(fileId, out var t) ? t : null; }

        public static string SignPayload(string id, long timestamp, long anchorSeq, int part, int parts, string rows) =>
            $"LEDGERROWS|{id}|{timestamp}|{anchorSeq}|{part}|{parts}|{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rows))).ToLowerInvariant()}";

        /// <summary>A tx counts only if Central (by its public key) signed exactly this id, time, window and rows.</summary>
        public static bool IsAuthentic(LedgerRowsTx tx, string centralPublicKey) =>
            string.Equals(tx.From, centralPublicKey, StringComparison.OrdinalIgnoreCase) &&
            tx.Rows.Length > 0 &&
            CentralRequestAuth.Verify(centralPublicKey,
                NetworkScope.Scope(SignPayload(tx.Id, tx.Timestamp, tx.AnchorSeq, tx.Part, tx.Parts, tx.Rows)), tx.Signature) &&
            SystemPq.CheckCentral(SignPayload(tx.Id, tx.Timestamp, tx.AnchorSeq, tx.Part, tx.Parts, tx.Rows), tx.PqSignature, tx.Timestamp) == null;

        /// <summary>A published term row read back: null when the row is not a term.</summary>
        public static (string FileId, string Status, long DeleteAfter)? ParseTerm(string? kind, string? refId)
        {
            if (kind == null || !kind.StartsWith(KindPrefix, StringComparison.Ordinal) || string.IsNullOrEmpty(refId)) return null;
            var i = refId.LastIndexOf(':');
            if (i <= 0 || !long.TryParse(refId[(i + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var deleteAfter)) return null;
            return (refId[..i], kind[KindPrefix.Length..], deleteAfter);
        }

        /// <summary>Reads new LedgerRows txs from the chain. Returns (txs read, txs rejected) or null when unreachable.</summary>
        public async Task<(int Read, int Rejected)?> SyncAsync(ILedgerRowsSource source, string centralPublicKey, int maxPages = 50)
        {
            int read = 0, rejected = 0;
            for (var page = 0; page < maxPages; page++)
            {
                var txs = await source.FetchAsync(AfterHeight, 100);
                if (txs == null) return read == 0 ? null : (read, rejected);
                if (txs.Count == 0) break;
                lock (_gate)
                {
                    // Chain order: block height, then window and part, then row order (later rows win).
                    foreach (var tx in txs.OrderBy(t => t.BlockHeight).ThenBy(t => t.AnchorSeq).ThenBy(t => t.Part))
                    {
                        read++;
                        if (!IsAuthentic(tx, centralPublicKey)) { rejected++; continue; }
                        List<Row> rows;
                        try { rows = JsonSerializer.Deserialize<List<Row>>(tx.Rows) ?? new(); }
                        catch (JsonException) { rejected++; continue; }
                        foreach (var r in rows)
                            if (ParseTerm(r.Kind, r.RefId) is { } t) Apply(t.FileId, t.Status, t.DeleteAfter, tx.BlockHeight);
                    }
                    _state.AfterHeight = Math.Max(_state.AfterHeight, txs.Max(t => t.BlockHeight));
                    Save();
                }
            }
            return (read, rejected);
        }

        private void Apply(string fileId, string status, long deleteAfter, long height)
        {
            _state.Items.TryGetValue(fileId, out var cur);
            if (cur != null && cur.Height > height) return; // older news
            _state.Items[fileId] = new Term
            {
                Status = status,
                DeleteAfter = deleteAfter,
                Blocks = cur?.Blocks,
                Height = height,
                // Paid again after a deletion would be a Central bug; the data is gone either way.
                Deleted = cur?.Deleted == true,
            };
        }

        /// <summary>Items the chain says may now be deleted and that this Store has not deleted yet.</summary>
        public List<(string FileId, Term Term)> Due(long nowUnix)
        {
            lock (_gate)
                return _state.Items.Where(kv => !kv.Value.Deleted && kv.Value.Height >= 0 && kv.Value.DeleteAfter > 0 && kv.Value.DeleteAfter <= nowUnix)
                    .Select(kv => (kv.Key, kv.Value)).ToList();
        }

        /// <summary>Records that this Store deleted the item (also items it learned about from its own monthly contracts).</summary>
        public void MarkDeleted(string fileId)
        {
            lock (_gate)
            {
                if (_state.Items.TryGetValue(fileId, out var t)) t.Deleted = true;
                else _state.Items[fileId] = new Term { Status = "unpaid", Deleted = true, Height = -1 };
                Save();
            }
        }

        private State Load(string legacyPath)
        {
            try
            {
                if (File.Exists(_path)) return JsonSerializer.Deserialize<State>(File.ReadAllText(_path)) ?? new State();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[StorageTerms] {_path} unreadable, re-reading the chain: {ex.Message}");
            }
            // First start on ledger terms: keep what only the old StorageTerm index knew (block lists, deletions).
            // Height -1 marks them as not yet confirmed by a term row, so nothing is deleted on their account.
            var state = new State();
            try
            {
                if (File.Exists(legacyPath))
                    foreach (var (id, t) in JsonSerializer.Deserialize<State>(File.ReadAllText(legacyPath))?.Items ?? new())
                        state.Items[id] = new Term { Status = t.Status, Blocks = t.Blocks, Deleted = t.Deleted, Height = -1 };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[StorageTerms] {legacyPath} unreadable, block lists not carried over: {ex.Message}");
            }
            return state;
        }

        private void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_state));
            File.Move(tmp, _path, overwrite: true);
        }
    }
}
