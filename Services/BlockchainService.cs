using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using DeltaniumStore.Models;

using Microsoft.Extensions.Logging;

namespace DeltaniumStore.Services
{
    /// <summary>
    /// Service for submitting transactions to the blockchain.
    /// Store submits a single StorageOperation transaction that includes the signed contract.
    /// </summary>
    public interface IBlockchainService
    {
        /// <summary>
        /// Submit a storage operation transaction with contract proof.
        /// </summary>
        Task<SubmitResult> SubmitStorageOperationAsync(FileMetadata metadata, StorageContract contract);

        /// <summary>
        /// Whether the Blocker already holds this tx (in a block or in its mempool). Null when the Blocker
        /// cannot be asked, so the caller must not assume either way.
        /// </summary>
        Task<bool?> IsTxKnownAsync(string txId);
    }

    public record SubmitResult(bool Success, string? ErrorMessage = null, HttpStatusCode? StatusCode = null);

    public class BlockchainService : IBlockchainService
    {
        private readonly HttpClient _httpClient;
        private readonly string _blockerApiUrl;
        private readonly string _storeNodePublicKey;
        private readonly ILogger<BlockchainService> _logger;
        private readonly Random _jitter = new();

        public BlockchainService(HttpClient httpClient, IConfiguration configuration, ILogger<BlockchainService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _blockerApiUrl = configuration["Blockchain:BlockerApi"] ?? "http://localhost:5003";
            _storeNodePublicKey = DeltaniumStore.Security.NodeKey.PublicKeyHex(configuration["Store:NodePublicKey"]) ?? "";
            if (string.IsNullOrEmpty(_storeNodePublicKey))
                _logger.LogWarning("[BlockchainService] No node public key (node key, node_info.json or Store:NodePublicKey).");
            
            _logger.LogInformation($"[BlockchainService] Initialized with BlockerApi: {_blockerApiUrl}");
        }

        private NBitcoin.Key? LoadNodeKey()
        {
            try { return DeltaniumStore.Security.NodeKey.Load(); }
            catch (Exception ex)
            {
                _logger.LogError("[BlockchainService] Node key unavailable, tx goes without the Store version: {Error}", ex.Message);
                return null;
            }
        }

        /// <summary>Signed Store version for a tx (message format shared with the Blocker's VersionAttestation).</summary>
        public static VersionOriginInfo? VersionOrigin(string txId, NBitcoin.Key? key)
        {
            if (key == null) return null;
            var version = BuildInfo.Version;
            var commit = BuildInfo.Commit;
            var message = $"DELTANIUM-TX-VERSION\n{txId}\nstore\n{version}\n{commit}";
            var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(NetworkScope.Scope(message)));
            var sig = Convert.ToBase64String(key.Sign(new NBitcoin.uint256(hash)).ToDER());
            return new VersionOriginInfo("store", version, commit, key.PubKey.ToHex(), sig, DeltaniumStore.Security.SystemPq.Sign(key, message));
        }

        public record VersionOriginInfo(
            [property: System.Text.Json.Serialization.JsonPropertyName("service")] string Service,
            [property: System.Text.Json.Serialization.JsonPropertyName("version")] string Version,
            [property: System.Text.Json.Serialization.JsonPropertyName("commit")] string Commit,
            [property: System.Text.Json.Serialization.JsonPropertyName("publicKey")] string PublicKey,
            [property: System.Text.Json.Serialization.JsonPropertyName("signature")] string Signature,
            // ML-DSA half (system context): required by the Blockers once this Store's key bound its ML-DSA key.
            [property: System.Text.Json.Serialization.JsonPropertyName("pqSignature")] string? PqSignature = null);

        /// <summary>
        /// Submit a StorageOperation transaction that includes contract proof.
        /// The contract itself proves the App agreed to pay the storage fee.
        /// </summary>
        public async Task<SubmitResult> SubmitStorageOperationAsync(FileMetadata metadata, StorageContract contract)
        {
            try
            {
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                // One contract → one StorageOperation: the id comes from the contract, so a retry (including
                // StorageOperationResubmitService) can be checked against the chain and is never a second tx.
                var txId = StorageOperationTxId(contract.ContractId);

                var txBody = new
                {
                    id = txId,
                    type = "StorageOperation",
                    from = contract.AppPublicKey,
                    to = contract.StorageNodePublicKey,
                    data = new
                    {
                        contractId = contract.ContractId,
                        fileId = metadata.FileId,
                        shareType = metadata.ShareType,
                        encryptedType = metadata.EncryptedType,
                        storageNodePubKey = _storeNodePublicKey,
                        contract = new
                        {
                            hash = contract.ContractHash,
                            appSignature = contract.AppSignature,
                            storageNodeSignature = contract.StorageNodeSignature,
                            storageNodePqSignature = contract.StorageNodePqSignature,
                            // Central confirmed the fee and the payment (required on a monthly contract).
                            centralSignature = contract.CentralSignature,
                            centralPqSignature = contract.CentralPqSignature,
                            content = StorageContract.GetContractContent(contract)
                        }
                    },
                    timestamp = timestamp,
                    fee = contract.TotalFee.ToString("F10", System.Globalization.CultureInfo.InvariantCulture) as string, // Use actual fee from contract
                    signature = contract.AppSignature,
                    signPayload = !string.IsNullOrEmpty(contract.ContractHash) ? contract.ContractHash : contract.MessageToSign,
                    // This Store's build, signed with its node key; the Blocker refuses a StorageOperation without it.
                    origin = VersionOrigin(txId, LoadNodeKey())
                };

                _logger.LogInformation($"[BlockchainService] Submitting StorageOperation tx: {txId}");
                
                // Compact JSON so Blocker's canonical rebuild from content matches (no whitespace difference)
                var options = new JsonSerializerOptions
                {
                    WriteIndented = false,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString | System.Text.Json.Serialization.JsonNumberHandling.WriteAsString
                };
                var json = JsonSerializer.Serialize(txBody, options);
                _logger.LogInformation("[BlockchainService] Submitting tx payload (length={Length})", json.Length);
                var requestUrl = $"{_blockerApiUrl}/api/tx/submit";
                var maxAttempts = 3;
                var delayMs = 500;

                string? lastError = null;
                HttpStatusCode? lastStatus = null;
                for (var attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    try
                    {
                        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                        var resp = await _httpClient.PostAsync(requestUrl, content);
                        if (resp.IsSuccessStatusCode)
                        {
                            _logger.LogInformation($"[BlockchainService] StorageOperation submitted: {txId}");
                            return new SubmitResult(true);
                        }

                        var errorBody = await resp.Content.ReadAsStringAsync();
                        if (resp.StatusCode == HttpStatusCode.Conflict)
                        {
                            // "Duplicate tx": the Blocker already has this contract's tx (an earlier attempt got through).
                            _logger.LogInformation($"[BlockchainService] StorageOperation {txId} already known to the Blocker.");
                            return new SubmitResult(true);
                        }
                        _logger.LogError($"[BlockchainService] Submit failed ({resp.StatusCode}): {errorBody}");
                        lastError = errorBody;
                        lastStatus = resp.StatusCode;

                        if (!ShouldRetry(resp.StatusCode) || attempt == maxAttempts)
                        {
                            return new SubmitResult(false, lastError, lastStatus);
                        }
                    }
                    catch (HttpRequestException ex)
                    {
                        _logger.LogError($"[BlockchainService] Submit attempt {attempt} failed: {ex.Message}");
                        lastError = ex.Message;
                        if (attempt == maxAttempts)
                        {
                            return new SubmitResult(false, lastError);
                        }
                    }

                    var jitterMs = _jitter.Next(0, 200);
                    await Task.Delay(delayMs + jitterMs);
                    delayMs *= 2;
                }

                return new SubmitResult(false, lastError, lastStatus);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[BlockchainService] Error submitting transaction: {ex.Message}");
                return new SubmitResult(false, ex.Message);
            }
        }

        /// <summary>Deterministic 32-hex tx id for a contract's StorageOperation.</summary>
        public static string StorageOperationTxId(string contractId)
        {
            var hash = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes("DELTANIUM-STORAGE-OPERATION\n" + contractId));
            return Convert.ToHexString(hash).ToLowerInvariant().Substring(0, 32);
        }

        public async Task<bool?> IsTxKnownAsync(string txId)
        {
            try
            {
                using var resp = await _httpClient.GetAsync($"{_blockerApiUrl}/api/explorer/txs/{Uri.EscapeDataString(txId)}");
                if (resp.IsSuccessStatusCode) return true;
                if (resp.StatusCode == HttpStatusCode.NotFound) return false;
                _logger.LogWarning("[BlockchainService] Tx lookup {TxId} returned {Status}", txId, resp.StatusCode);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[BlockchainService] Tx lookup {TxId} failed: {Error}", txId, ex.Message);
                return null;
            }
        }

        private static bool ShouldRetry(HttpStatusCode statusCode)
        {
            var code = (int)statusCode;
            return code == 408 || code == 429 || code >= 500;
        }

    }
}
