using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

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

    private readonly ISolanaTokenQuery _tokenQuery;
    private readonly ILogger<V1SecurityCheckService> _logger;

    public V1SecurityCheckService(ISolanaTokenQuery tokenQuery, ILogger<V1SecurityCheckService> logger)
    {
        _tokenQuery = tokenQuery;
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
            // Paralelni 2 RPC calls: mint + bonding curve. Cele cekani RPC + retry plyne soubezne.
            var mintTask = _tokenQuery.GetAccountInfoAsync(mint, ct);
            var bcTask = _tokenQuery.GetAccountInfoAsync(bondingCurveKey, ct);
            await Task.WhenAll(mintTask, bcTask);

            var mintAccount = await mintTask;
            var bcAccountResult = await bcTask;

            if (mintAccount == null)
            {
                fail |= V1FailReason.MintRpcUnavailable;
                notes.Add("mint account not found after retry");
            }
            else
            {
                isToken2022 = mintAccount.OwnerProgramId == Token2022ProgramId;
                if (isToken2022)
                {
                    fail |= V1FailReason.Token2022Detected;
                }

                var dataB64 = mintAccount.DataBase64;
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

                        if (isToken2022 && raw.Length > 166)
                        {
                            var ext = ScanToken2022Extensions(raw);
                            if (ext.HasTransferHook) { fail |= V1FailReason.TransferHookActive; notes.Add("transfer-hook"); }
                            if (ext.HasPermanentDelegate) { fail |= V1FailReason.PermanentDelegateActive; notes.Add("permanent-delegate"); }
                            if (ext.HasTransferFeeConfig) { fail |= V1FailReason.TransferFeeActive; notes.Add("transfer-fee (sell tax)"); }
                            if (ext.HasMintCloseAuthority) { fail |= V1FailReason.MintCloseAuthorityActive; notes.Add("mint-close-authority"); }
                            if (ext.HasDefaultAccountStateFrozen) { fail |= V1FailReason.DefaultFrozenStateActive; notes.Add("default-frozen-state"); }
                            if (ext.HasNonTransferable) { fail |= V1FailReason.NonTransferableActive; notes.Add("non-transferable"); }
                            if (ext.HasConfidentialTransferMint) { fail |= V1FailReason.ConfidentialTransferActive; notes.Add("confidential-transfer"); }
                            // Forward-compat: log neznáme typy pro pozdější analýzu (Pump.fun může v budoucnu používat nové extensions).
                            if (ext.UnknownTypes != null && ext.UnknownTypes.Count > 0)
                            {
                                _logger.LogWarning("V1: mint {Mint} ma neznáme Token-2022 extensions: {Types}",
                                    mint, string.Join(",", ext.UnknownTypes));
                                notes.Add($"unknown-ext:{string.Join(",", ext.UnknownTypes)}");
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

            var bcAccount = bcAccountResult;
            if (bcAccount == null)
            {
                fail |= V1FailReason.BondingCurveRpcUnavailable;
                notes.Add("bonding curve account not found after retry");
            }
            else
            {
                var bcData = bcAccount.DataBase64;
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

    /// <summary>
    /// SPL Token Mint layout (82 bytes legacy):
    ///  0-3:   mint_authority_option (u32)
    ///  46-49: freeze_authority_option (u32)
    /// Token-2022 ma stejny prefix, takze parser funguje pro oba.
    /// </summary>
    internal static bool TryParseMint(byte[] data, out bool hasMintAuthority, out bool hasFreezeAuthority)
    {
        hasMintAuthority = false;
        hasFreezeAuthority = false;
        if (data.Length < 50) return false;

        hasMintAuthority = BitConverter.ToUInt32(data, 0) == 1;
        hasFreezeAuthority = BitConverter.ToUInt32(data, 46) == 1;
        return true;
    }

    /// <summary>
    /// Token-2022 Mint layout:
    ///   0..82:   base mint data (kompatibilni se SPL Token)
    ///   82..165: padding pro size symmetry s Account
    ///   165:     account_type byte (1 = Mint, 2 = Account)
    ///   166..:   TLV extensions [type:u16 LE][length:u16 LE][data:length B]
    ///
    /// Detekované dangerous typy (Sprint 2.6/2.7): 1, 3, 4, 6, 9, 12, 14.
    /// Token-2022 spec ma 30+ types, my pokryvame jen ty ktere mohou indikovat honeypot/rugpull.
    /// Forward compat: neznáme typy se logují (UnknownTypes prop) pro pozdejsi analyzu.
    /// </summary>
    internal static Token2022Extensions ScanToken2022Extensions(byte[] data)
    {
        var ext = new Token2022Extensions { UnknownTypes = new List<ushort>() };
        const int accountTypeIndex = 165;
        const int tlvStart = 166;

        if (data.Length <= tlvStart) return ext;
        if (data[accountTypeIndex] != 1) return ext;

        var i = tlvStart;
        while (i + 4 <= data.Length)
        {
            var type = BitConverter.ToUInt16(data, i);
            var length = BitConverter.ToUInt16(data, i + 2);
            if (type == 0) break;
            if (i + 4 + length > data.Length) break;

            switch (type)
            {
                case 1: ext.HasTransferFeeConfig = true; break;
                case 3: ext.HasMintCloseAuthority = true; break;
                case 4: ext.HasConfidentialTransferMint = true; break;
                case 6: ext.HasDefaultAccountStateFrozen = TryReadDefaultAccountStateFrozen(data, i + 4, length); break;
                case 9: ext.HasNonTransferable = true; break;
                case 12: ext.HasPermanentDelegate = true; break;
                case 14: ext.HasTransferHook = true; break;
                // Known-safe typy (info pro skip):
                //   2 = TransferFeeAmount (account-only, neaplikovatelny na mint)
                //   7 = ImmutableOwner (account-only)
                //   8 = MemoTransfer (account-only)
                //   11 = CpiGuard (account-only)
                //   16-23 = Metadata pointer/value, Group pointer/value (info, ne risk)
                case 2 or 7 or 8 or 11 or 16 or 17 or 18 or 19 or 20 or 21 or 22 or 23:
                    break; // explicitly known-safe
                default:
                    ext.UnknownTypes.Add(type); // forward-compat: log + analyze later
                    break;
            }

            i += 4 + length;
            if (length == 0 && type != 0) i += 1;
        }

        return ext;
    }

    /// <summary>
    /// DefaultAccountState extension data: 1 byte enum (0=Uninitialized, 1=Initialized, 2=Frozen).
    /// Frozen znamena ze nove accounty startuji v zmrazeném stavu = honeypot.
    /// </summary>
    private static bool TryReadDefaultAccountStateFrozen(byte[] data, int valueStart, int length)
    {
        if (length < 1 || valueStart + 1 > data.Length) return false;
        return data[valueStart] == 2; // 2 = Frozen
    }

    internal struct Token2022Extensions
    {
        public bool HasTransferHook;
        public bool HasPermanentDelegate;
        public bool HasTransferFeeConfig;
        public bool HasMintCloseAuthority;
        public bool HasDefaultAccountStateFrozen;
        public bool HasNonTransferable;
        public bool HasConfidentialTransferMint;
        /// <summary>Neznáme extension typy — forward-compat log pro pozdější analýzu.</summary>
        public List<ushort> UnknownTypes;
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
    internal static bool TryParseBondingCurve(byte[] data, out bool complete, out ulong virtualSolReserves)
    {
        complete = false;
        virtualSolReserves = 0;
        if (data.Length < 49) return false;

        virtualSolReserves = BitConverter.ToUInt64(data, 16);
        complete = data[48] != 0;
        return true;
    }
}
