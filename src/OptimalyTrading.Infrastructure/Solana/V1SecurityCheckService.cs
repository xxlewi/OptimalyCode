using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;
using Solnet.Rpc;
using Solnet.Rpc.Models;
using Solnet.Rpc.Types;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V1 Bezpečnostní check přes Solana RPC.
/// Pro daný mint zjišťuje:
///  - Mint authority disabled (nikdo nemůže donatisknout supply)
///  - Freeze authority disabled (nikdo nezmrazí holders = anti-honeypot)
///  - Bonding curve PDA validní (Pump.fun layout, complete=false)
///  - Token-2022 detection (transfer hooks = potential honeypot)
/// Built-in retry: pokud RPC vrátí Result.Value=null, čeká 5s a zkusí 1× znovu.
/// </summary>
public sealed class V1SecurityCheckService : IV1SecurityCheckService
{
    // Solana program IDs (base58).
    private const string TokenProgramId = "TokenkegQfeZyiNwAJbNbGKPFXCWuBvf9Ss623VQ5DA";
    private const string Token2022ProgramId = "TokenzQdBNbLqP5VEhdkAS6EPFLC1PHnBqCXEpPxuEb";

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly IRpcClient _rpc;
    private readonly ILogger<V1SecurityCheckService> _logger;

    public V1SecurityCheckService(IRpcClient rpc, ILogger<V1SecurityCheckService> logger)
    {
        _rpc = rpc;
        _logger = logger;
    }

    public async Task<V1SecurityCheckResult> CheckAsync(string mint, string bondingCurveKey, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var notes = new List<string>();
        var fail = V1FailReason.None;
        var mintAuthorityDisabled = false;
        var freezeAuthorityDisabled = false;
        var bondingCurveOk = false;
        var isToken2022 = false;

        try
        {
            var mintAccount = await GetAccountWithRetryAsync(mint, ct);
            if (mintAccount == null)
            {
                fail |= V1FailReason.MintRpcUnavailable;
                notes.Add("mint account not found after retry");
            }
            else
            {
                isToken2022 = mintAccount.Owner == Token2022ProgramId;
                if (isToken2022)
                {
                    fail |= V1FailReason.Token2022Detected;
                }

                var dataB64 = mintAccount.Data?.FirstOrDefault();
                if (string.IsNullOrEmpty(dataB64))
                {
                    fail |= V1FailReason.MintLayoutInvalid;
                    notes.Add("mint account has no data");
                }
                else
                {
                    var raw = Convert.FromBase64String(dataB64);
                    if (TryParseMint(raw, out var hasMintAuthority, out var hasFreezeAuthority))
                    {
                        mintAuthorityDisabled = !hasMintAuthority;
                        freezeAuthorityDisabled = !hasFreezeAuthority;
                        if (!mintAuthorityDisabled) fail |= V1FailReason.MintAuthorityActive;
                        if (!freezeAuthorityDisabled) fail |= V1FailReason.FreezeAuthorityActive;

                        if (isToken2022 && raw.Length > 165)
                        {
                            var ext = ScanToken2022Extensions(raw);
                            if (ext.HasTransferHook)
                            {
                                fail |= V1FailReason.TransferHookActive;
                                notes.Add("transfer hook extension (honeypot risk)");
                            }
                            if (ext.HasPermanentDelegate)
                            {
                                fail |= V1FailReason.PermanentDelegateActive;
                                notes.Add("permanent delegate extension");
                            }
                        }
                    }
                    else
                    {
                        fail |= V1FailReason.MintLayoutInvalid;
                        notes.Add($"mint layout unexpected (size={raw.Length})");
                    }
                }
            }

            var bcAccount = await GetAccountWithRetryAsync(bondingCurveKey, ct);
            if (bcAccount == null)
            {
                fail |= V1FailReason.BondingCurveRpcUnavailable;
                notes.Add("bonding curve account not found after retry");
            }
            else
            {
                var bcData = bcAccount.Data?.FirstOrDefault();
                if (string.IsNullOrEmpty(bcData))
                {
                    fail |= V1FailReason.BondingCurveInvalid;
                    notes.Add("bonding curve has no data");
                }
                else
                {
                    var bcBytes = Convert.FromBase64String(bcData);
                    if (TryParseBondingCurve(bcBytes, out var complete, out var virtualSol))
                    {
                        if (complete)
                        {
                            fail |= V1FailReason.BondingCurveComplete;
                            notes.Add("bonding curve complete (token migrated)");
                        }
                        else if (virtualSol == 0)
                        {
                            fail |= V1FailReason.BondingCurveInvalid;
                            notes.Add("bonding curve has zero SOL");
                        }
                        else
                        {
                            bondingCurveOk = true;
                        }
                    }
                    else
                    {
                        fail |= V1FailReason.BondingCurveInvalid;
                        notes.Add($"bonding curve layout unexpected (size={bcBytes.Length})");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "V1 RPC check failed for mint {Mint}", mint);
            fail |= V1FailReason.Exception;
            notes.Add($"exception: {ex.GetType().Name}");
        }

        sw.Stop();

        return new V1SecurityCheckResult
        {
            Mint = mint,
            BondingCurveKey = bondingCurveKey,
            MintAuthorityDisabled = mintAuthorityDisabled,
            FreezeAuthorityDisabled = freezeAuthorityDisabled,
            BondingCurveOk = bondingCurveOk,
            IsToken2022 = isToken2022,
            FailReasons = fail,
            Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
            DurationMs = (int)sw.ElapsedMilliseconds,
            CheckedAtUtc = DateTime.UtcNow
        };
    }

    private async Task<AccountInfo?> GetAccountWithRetryAsync(string address, CancellationToken ct)
    {
        var first = await _rpc.GetAccountInfoAsync(address, Commitment.Processed);
        if (first.WasSuccessful && first.Result?.Value != null) return first.Result.Value;

        // Retry — Solana RPC mohl mít node lag.
        try { await Task.Delay(RetryDelay, ct); }
        catch (OperationCanceledException) { return null; }

        var second = await _rpc.GetAccountInfoAsync(address, Commitment.Processed);
        return (second.WasSuccessful && second.Result?.Value != null) ? second.Result.Value : null;
    }

    /// <summary>
    /// SPL Token Mint layout (82 bytes legacy):
    ///  0-3:   mint_authority_option (u32)
    ///  46-49: freeze_authority_option (u32)
    /// Token-2022 ma stejny prefix, takze parser funguje pro oba.
    /// </summary>
    private static bool TryParseMint(byte[] data, out bool hasMintAuthority, out bool hasFreezeAuthority)
    {
        hasMintAuthority = false;
        hasFreezeAuthority = false;
        if (data.Length < 50) return false;

        hasMintAuthority = BitConverter.ToUInt32(data, 0) == 1;
        hasFreezeAuthority = BitConverter.ToUInt32(data, 46) == 1;
        return true;
    }

    /// <summary>
    /// Token-2022 mint má za 82-byte legacy header + 1 byte account_type tag + TLV extensions.
    /// TLV format: [type:u16 LE][length:u16 LE][data:length B]
    /// Detekované extension typy:
    ///   12 = PermanentDelegate
    ///   14 = TransferHook
    /// </summary>
    private static (bool HasTransferHook, bool HasPermanentDelegate) ScanToken2022Extensions(byte[] data)
    {
        var hasTransferHook = false;
        var hasPermanentDelegate = false;

        // Header (82) + account_type (1) = 83. Extensions zaciaji od indexu 165 (pad pro Account size symmetry).
        const int extStart = 165;
        if (data.Length <= extStart) return (false, false);

        var i = extStart;
        while (i + 4 <= data.Length)
        {
            var type = BitConverter.ToUInt16(data, i);
            var length = BitConverter.ToUInt16(data, i + 2);
            if (type == 0 && length == 0) break; // konec / padding

            if (type == 12) hasPermanentDelegate = true;
            if (type == 14) hasTransferHook = true;

            i += 4 + length;
            if (length == 0) break;
        }

        return (hasTransferHook, hasPermanentDelegate);
    }

    /// <summary>
    /// Pump.fun bonding curve layout (49 bytes):
    ///  0-7:   discriminator
    ///  8-15:  virtualTokenReserves (u64)
    ///  16-23: virtualSolReserves (u64)
    ///  24-31: realTokenReserves (u64)
    ///  32-39: realSolReserves (u64)
    ///  40-47: tokenTotalSupply (u64)
    ///  48:    complete (bool)
    /// </summary>
    private static bool TryParseBondingCurve(byte[] data, out bool complete, out ulong virtualSolReserves)
    {
        complete = false;
        virtualSolReserves = 0;
        if (data.Length < 49) return false;

        virtualSolReserves = BitConverter.ToUInt64(data, 16);
        complete = data[48] != 0;
        return true;
    }
}
