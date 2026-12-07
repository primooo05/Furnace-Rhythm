using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace FurnaceRhythm.Domain
{
    /// <summary>What a redeem code gives.</summary>
    public enum FurnaceRedeemRewardKind
    {
        /// <summary>One hammer.</summary>
        Hammer = 0,
        /// <summary>Every hammer in the catalog.</summary>
        AllHammers = 1,
        /// <summary>A fixed amount of Forge Coins.</summary>
        Coins = 2
    }

    /// <summary>Result of trying a code.</summary>
    public enum FurnaceRedeemStatus
    {
        /// <summary>The reward was granted.</summary>
        Redeemed = 0,
        /// <summary>Nothing was typed.</summary>
        Empty = 1,
        /// <summary>There is no active smith to receive the reward.</summary>
        NoCharacter = 2,
        /// <summary>The code does not exist.</summary>
        Invalid = 3,
        /// <summary>This smith already used the code.</summary>
        AlreadyRedeemed = 4,
        /// <summary>The smith already owns everything the code gives.</summary>
        AlreadyOwned = 5,
        /// <summary>The coins would overflow the wallet.</summary>
        WalletFull = 6
    }

    /// <summary>
    /// One redeem code. Only a salted SHA-256 hash of the code is stored, so the plain codes never appear in the source or the
    /// build. Use <see cref="FurnaceRedeem.HashOf"/> to make the hash of a new code.
    /// </summary>
    public sealed class FurnaceRedeemCode
    {
        /// <summary>Largest coin amount one code may give.</summary>
        public const long MaxCoins = 1_000_000L;

        /// <summary>Creates a code.</summary>
        /// <param name="hash">Hash from <see cref="FurnaceRedeem.HashOf"/>: 64 lowercase hex characters.</param>
        /// <param name="kind">What it gives.</param>
        /// <param name="hammerId">Hammer ID for <see cref="FurnaceRedeemRewardKind.Hammer"/>; otherwise ignored.</param>
        /// <param name="coins">Coins for <see cref="FurnaceRedeemRewardKind.Coins"/>, 1–<see cref="MaxCoins"/>; otherwise ignored.</param>
        /// <exception cref="ArgumentException">A value is invalid.</exception>
        public FurnaceRedeemCode(string hash, FurnaceRedeemRewardKind kind, string hammerId = null, long coins = 0L)
        {
            if (!FurnaceRedeem.IsValidHash(hash))
                throw new ArgumentException("A redeem code hash must be 64 lowercase hex characters.", nameof(hash));
            if (!Enum.IsDefined(typeof(FurnaceRedeemRewardKind), kind))
                throw new ArgumentException("Unknown redeem reward.", nameof(kind));
            if (kind == FurnaceRedeemRewardKind.Hammer && !FurnaceRaceDefinition.IsValidId(hammerId))
                throw new ArgumentException("A hammer code needs a valid hammer ID.", nameof(hammerId));
            if (kind == FurnaceRedeemRewardKind.Coins && (coins < 1 || coins > MaxCoins))
                throw new ArgumentException("A coin code gives 1-" + MaxCoins + " coins.", nameof(coins));

            Hash = hash;
            Kind = kind;
            HammerId = kind == FurnaceRedeemRewardKind.Hammer ? hammerId : string.Empty;
            Coins = kind == FurnaceRedeemRewardKind.Coins ? coins : 0L;
        }

        /// <summary>Gets the code's hash.</summary>
        public string Hash { get; }
        /// <summary>Gets what it gives.</summary>
        public FurnaceRedeemRewardKind Kind { get; }
        /// <summary>Gets the hammer it gives, or empty.</summary>
        public string HammerId { get; }
        /// <summary>Gets the coins it gives, or 0.</summary>
        public long Coins { get; }
    }

    /// <summary>The set of codes the game accepts. Every hammer code must name a hammer in the catalog.</summary>
    public sealed class FurnaceRedeemCatalog
    {
        private readonly Dictionary<string, FurnaceRedeemCode> _byHash = new Dictionary<string, FurnaceRedeemCode>();

        /// <summary>Creates the catalog.</summary>
        /// <param name="codes">Codes; hashes must be unique.</param>
        /// <param name="hammers">Hammer catalog the codes grant from.</param>
        /// <exception cref="ArgumentException">A code is repeated or names an unknown hammer.</exception>
        public FurnaceRedeemCatalog(IEnumerable<FurnaceRedeemCode> codes, FurnaceHammerCatalog hammers)
        {
            Hammers = hammers ?? throw new ArgumentNullException(nameof(hammers));
            foreach (FurnaceRedeemCode code in codes ?? throw new ArgumentNullException(nameof(codes)))
            {
                if (code == null || _byHash.ContainsKey(code.Hash))
                    throw new ArgumentException("Redeem codes must be unique.", nameof(codes));
                if (code.Kind == FurnaceRedeemRewardKind.Hammer && !hammers.TryGet(code.HammerId, out _))
                    throw new ArgumentException("A redeem code names unknown hammer '" + code.HammerId + "'.", nameof(codes));
                _byHash.Add(code.Hash, code);
            }
        }

        /// <summary>Gets the hammer catalog.</summary>
        public FurnaceHammerCatalog Hammers { get; }

        /// <summary>Gets the number of codes.</summary>
        public int Count => _byHash.Count;

        /// <summary>Finds the code a player typed.</summary>
        /// <param name="input">Typed text; case, spaces and dashes are ignored.</param>
        /// <param name="code">The code, when found.</param>
        /// <returns>True when the code exists.</returns>
        public bool TryFind(string input, out FurnaceRedeemCode code)
        {
            code = null;
            string normalized = FurnaceRedeem.Normalize(input);
            return normalized.Length > 0 && _byHash.TryGetValue(FurnaceRedeem.HashOf(normalized), out code);
        }
    }

    /// <summary>What a successful (or refused) redemption gave.</summary>
    public sealed class FurnaceRedeemResult
    {
        internal FurnaceRedeemResult(FurnaceRedeemRewardKind kind, IReadOnlyList<FurnaceHammerDefinition> hammers, long coins)
        {
            Kind = kind;
            Hammers = hammers;
            Coins = coins;
        }

        /// <summary>Gets the kind of reward.</summary>
        public FurnaceRedeemRewardKind Kind { get; }
        /// <summary>Gets the hammers granted.</summary>
        public IReadOnlyList<FurnaceHammerDefinition> Hammers { get; }
        /// <summary>Gets the coins granted.</summary>
        public long Coins { get; }
    }

    /// <summary>
    /// Redeems codes. This is the only place codes grant anything: the reward and the "used" mark are applied together, a smith can
    /// use each code once, and a refused code changes nothing.
    /// </summary>
    public static class FurnaceRedeem
    {
        /// <summary>Counter of codes redeemed.</summary>
        public const string Counter = "codes_redeemed";
        /// <summary>Longest code, after removing spaces and dashes.</summary>
        public const int MaxLength = 32;

        private const string Salt = "furnace-rhythm/redeem/v1:";

        /// <summary>Uppercases a typed code and keeps only letters and digits, so "abcd efgh-1234" matches "ABCD-EFGH-1234".</summary>
        /// <param name="input">Typed text.</param>
        /// <returns>The normalized code, at most <see cref="MaxLength"/> characters; empty for null.</returns>
        public static string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;
            StringBuilder builder = new StringBuilder(Math.Min(input.Length, MaxLength));
            foreach (char c in input.ToUpperInvariant())
            {
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                {
                    if (builder.Length == MaxLength)
                        return string.Empty;
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }

        /// <summary>Gets the stored hash of a code.</summary>
        /// <param name="code">The code, as typed or normalized.</param>
        /// <returns>64 lowercase hex characters.</returns>
        public static string HashOf(string code)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Salt + Normalize(code)));
                StringBuilder hex = new StringBuilder(64);
                foreach (byte b in bytes)
                    hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        /// <summary>Gets whether text is a valid code hash.</summary>
        /// <param name="hash">Text.</param>
        /// <returns>True for 64 lowercase hex characters.</returns>
        public static bool IsValidHash(string hash)
        {
            if (hash == null || hash.Length != 64)
                return false;
            foreach (char c in hash)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')))
                    return false;
            }

            return true;
        }

        /// <summary>Tries a code for a smith.</summary>
        /// <param name="character">The active smith, or null.</param>
        /// <param name="codes">Accepted codes.</param>
        /// <param name="input">Typed text.</param>
        /// <param name="result">What was granted, when redeemed.</param>
        /// <returns>The outcome.</returns>
        public static FurnaceRedeemStatus Redeem(FurnaceCharacter character, FurnaceRedeemCatalog codes, string input, out FurnaceRedeemResult result)
        {
            if (codes == null)
                throw new ArgumentNullException(nameof(codes));

            result = null;
            if (Normalize(input).Length == 0)
                return FurnaceRedeemStatus.Empty;
            if (character == null)
                return FurnaceRedeemStatus.NoCharacter;
            if (!codes.TryFind(input, out FurnaceRedeemCode code))
                return FurnaceRedeemStatus.Invalid;
            if (character.HasRedeemed(code.Hash) || character.RedeemedCodes.Count >= FurnaceCharacter.MaxRedeemedCodes)
                return FurnaceRedeemStatus.AlreadyRedeemed;

            List<FurnaceHammerDefinition> granted = new List<FurnaceHammerDefinition>();
            switch (code.Kind)
            {
                case FurnaceRedeemRewardKind.Coins:
                    if (!character.Wallet.TryAdd(code.Coins))
                        return FurnaceRedeemStatus.WalletFull;
                    break;

                default:
                    List<FurnaceHammerDefinition> wanted = new List<FurnaceHammerDefinition>();
                    if (code.Kind == FurnaceRedeemRewardKind.Hammer)
                    {
                        codes.Hammers.TryGet(code.HammerId, out FurnaceHammerDefinition hammer);
                        wanted.Add(hammer);
                    }
                    else
                    {
                        wanted.AddRange(codes.Hammers.Hammers);
                    }

                    foreach (FurnaceHammerDefinition hammer in wanted)
                    {
                        if (!character.OwnsHammer(hammer.Id))
                            granted.Add(hammer);
                    }

                    if (granted.Count == 0)
                        return FurnaceRedeemStatus.AlreadyOwned;
                    if (character.OwnedHammers.Count + granted.Count > FurnaceCharacter.MaxHammers)
                        return FurnaceRedeemStatus.AlreadyOwned;
                    foreach (FurnaceHammerDefinition hammer in granted)
                        character.AddHammer(hammer.Id);
                    break;
            }

            character.MarkRedeemed(code.Hash);
            character.Stats.AddToCounter(Counter, 1);
            result = new FurnaceRedeemResult(code.Kind, granted, code.Coins);
            return FurnaceRedeemStatus.Redeemed;
        }
    }
}
