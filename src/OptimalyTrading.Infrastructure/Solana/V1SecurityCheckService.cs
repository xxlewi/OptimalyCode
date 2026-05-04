using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using Solnet.Rpc;
using Solnet.Rpc.Types;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V1 Bezpečnostní check přes Solana RPC.
/// Pro daný mint zjišťuje:
///  - Mint authority disabled (nikdo nemůže donatisknout supply)
///  - Freeze authority disabled (nikdo nezmrazí holders = anti-honeypot)
///  - Bonding curve PDA existuje a má očekávaná data
/// </summary>
public sealed class V1SecurityCheckService : IV1SecurityCheckService
{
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
        var mintAuthorityDisabled = false;
        var freezeAuthorityDisabled = false;
        var bondingCurveOk = false;

        try
        {
            var mintAccount = await _rpc.GetAccountInfoAsync(mint, Commitment.Processed);
            if (!mintAccount.WasSuccessful || mintAccount.Result?.Value == null)
            {
                notes.Add($"mint RPC failed: {mintAccount.Reason ?? "no data"}");
            }
            else
            {
                var dataB64 = mintAccount.Result.Value.Data?.FirstOrDefault();
                if (string.IsNullOrEmpty(dataB64))
                {
                    notes.Add("mint account has no data");
                }
                else
                {
                    var raw = Convert.FromBase64String(dataB64);
                    if (TryParseMint(raw, out var hasMintAuthority, out var hasFreezeAuthority))
                    {
                        mintAuthorityDisabled = !hasMintAuthority;
                        freezeAuthorityDisabled = !hasFreezeAuthority;
                    }
                    else
                    {
                        notes.Add($"mint data layout unexpected (size={raw.Length})");
                    }
                }
            }

            // Bonding curve check: account musi existovat a mit data (Pump.fun curve = ~150 bytes).
            var bcAccount = await _rpc.GetAccountInfoAsync(bondingCurveKey, Commitment.Processed);
            if (bcAccount.WasSuccessful && bcAccount.Result?.Value != null)
            {
                var bcData = bcAccount.Result.Value.Data?.FirstOrDefault();
                if (!string.IsNullOrEmpty(bcData))
                {
                    var bcBytes = Convert.FromBase64String(bcData);
                    bondingCurveOk = bcBytes.Length >= 40;
                    if (!bondingCurveOk) notes.Add($"bonding curve data too small ({bcBytes.Length}B)");
                }
                else
                {
                    notes.Add("bonding curve has no data");
                }
            }
            else
            {
                notes.Add($"bonding curve RPC failed: {bcAccount.Reason ?? "no data"}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "V1 RPC check failed for mint {Mint}", mint);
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
            Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
            DurationMs = (int)sw.ElapsedMilliseconds,
            CheckedAtUtc = DateTime.UtcNow
        };
    }

    /// <summary>
    /// SPL Token Mint account layout (82 bytes):
    ///  0-3:   mint_authority_option (u32, 0=none, 1=present)
    ///  4-35:  mint_authority pubkey (32 bytes)
    ///  36-43: supply (u64)
    ///  44:    decimals (u8)
    ///  45:    is_initialized (u8)
    ///  46-49: freeze_authority_option (u32, 0=none, 1=present)
    ///  50-81: freeze_authority pubkey (32 bytes)
    /// Token-2022 ma pripadne vetsi data — checkneme jen prefix.
    /// </summary>
    private static bool TryParseMint(byte[] data, out bool hasMintAuthority, out bool hasFreezeAuthority)
    {
        hasMintAuthority = false;
        hasFreezeAuthority = false;
        if (data.Length < 50) return false;

        var mintAuthOption = BitConverter.ToUInt32(data, 0);
        var freezeAuthOption = BitConverter.ToUInt32(data, 46);

        hasMintAuthority = mintAuthOption == 1;
        hasFreezeAuthority = freezeAuthOption == 1;
        return true;
    }
}
