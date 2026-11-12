using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// Dynadot's own words for the closed sets the plugin reads and writes, each written once in an explicit table. A word
/// outside a table is not guessed at: the reading methods answer null and the caller treats the answer as unexpected,
/// so a word the documentation does not give can never be taken for a state. A word is compared exactly, with an
/// ordinal comparison, without trimming and in the case the table gives, because the documentation shows no
/// variants.
/// </summary>
internal static class DynadotWords
{
    /// <summary>The glue type word that means Dynadot hosts the zone of the domain.</summary>
    public const string HostedZone = "dns";

    /// <summary>The premium word of a name that is not a premium name.</summary>
    private const string NotPremium = "no";

    /// <summary>The premium words of a name that is a premium name, or may be one.</summary>
    private static readonly string[] PremiumNames = ["yes", "unknown"];

    /// <summary>
    /// The flag words of an answer and the flags they stand for. The documentation types a flag as a boolean and its
    /// examples write the words in this spelling, so no other spelling is a flag.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, bool> FlagWords =
        new Dictionary<string, bool>(StringComparer.Ordinal)
        {
            ["Yes"] = true,
            ["No"] = false,
        };

    /// <summary>The status word of a domain that is registered and usable.</summary>
    private const string ActiveStatus = "active";

    /// <summary>The words the documentation lists for a domain status that is not active, each one final.</summary>
    private static readonly string[] EndedStatuses =
    [
        "deleted grace",
        "transferaway",
        "expired",
        "moved (pull)",
        "deleted by cust",
        "deleted by admin",
        "moved (push)",
        "tag released",
        "moved (expired auction)",
        "moved (sold)",
        "deleted by registry",
        "moved (user auction)",
        "transferaway (expired auction)",
        "transferaway (user auction)",
        "transferaway (listing)",
        "moved (last chance auction)",
        "expired (pull)",
        "installment (push back to seller)",
        "moved (portfolio auction)",
        "moved (registry auction)",
        "installment (reverse push back to seller)",
        "expired (auction)",
    ];

    /// <summary>The order item words of the documentation for a transfer that is complete.</summary>
    private static readonly string[] TransferredStatuses = ["Transferred"];

    /// <summary>The order item words of the documentation for a transfer that is still being worked on.</summary>
    private static readonly string[] PendingTransferStatuses = ["Created", "Added"];

    /// <summary>The order item words of the documentation for a transfer that failed or was cancelled.</summary>
    private static readonly string[] FailedTransferStatuses = ["Failed", "Not Transfered", "Cancelled", "Canceled"];

    /// <summary>The renewal words, in both directions.</summary>
    private static readonly IReadOnlyDictionary<DynadotRenewOption, string> RenewWords =
        new Dictionary<DynadotRenewOption, string>
        {
            [DynadotRenewOption.Auto] = "auto",
            [DynadotRenewOption.DoNot] = "donot",
            [DynadotRenewOption.Reset] = "reset",
        };

    /// <summary>The privacy words, in both directions.</summary>
    private static readonly IReadOnlyDictionary<DynadotPrivacy, string> PrivacyWords =
        new Dictionary<DynadotPrivacy, string>
        {
            [DynadotPrivacy.Off] = "off",
            [DynadotPrivacy.Partial] = "partial",
            [DynadotPrivacy.Full] = "full",
        };

    /// <summary>The words of the record types the plugin can write, in both directions.</summary>
    private static readonly IReadOnlyDictionary<RegistrarDnsRecordType, string> RecordWords =
        new Dictionary<RegistrarDnsRecordType, string>
        {
            [RegistrarDnsRecordType.A] = "a",
            [RegistrarDnsRecordType.Aaaa] = "aaaa",
            [RegistrarDnsRecordType.Cname] = "cname",
            [RegistrarDnsRecordType.Mx] = "mx",
            [RegistrarDnsRecordType.Txt] = "txt",
            [RegistrarDnsRecordType.Ns] = "ns",
        };

    /// <summary>Reads the status word of a domain.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>
    /// Active for the active word, Failed for every other word of the documentation, which are all final, and null for
    /// a word that is not in the documentation.
    /// </returns>
    public static DynadotDomainStatus? DomainStatus(string word)
    {
        if (word == ActiveStatus)
        {
            return DynadotDomainStatus.Active;
        }

        return EndedStatuses.Contains(word, StringComparer.Ordinal) ? DynadotDomainStatus.Failed : null;
    }

    /// <summary>Reads the status word of a transfer order.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>The state, or null for a word that is not in the documentation.</returns>
    public static DynadotTransferState? TransferState(string word)
    {
        if (TransferredStatuses.Contains(word, StringComparer.Ordinal))
        {
            return DynadotTransferState.Transferred;
        }

        if (PendingTransferStatuses.Contains(word, StringComparer.Ordinal))
        {
            return DynadotTransferState.Pending;
        }

        return FailedTransferStatuses.Contains(word, StringComparer.Ordinal)
            ? DynadotTransferState.Failed
            : null;
    }

    /// <summary>Reads the premium word of a search answer.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>
    /// False for a name that is not a premium name, true for a premium name and for one whose price is not known, and
    /// null for a word that is not in the documentation.
    /// </returns>
    public static bool? IsPremium(string word)
    {
        if (word == NotPremium)
        {
            return false;
        }

        return PremiumNames.Contains(word, StringComparer.Ordinal) ? true : null;
    }

    /// <summary>Reads the word of a flag, such as the availability of a name or the lock of a domain.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>The flag, or null for a word that is not in the documentation.</returns>
    public static bool? Flag(string word)
    {
        return FlagWords.TryGetValue(word, out var flag) ? flag : null;
    }

    /// <summary>Reads the renewal word of a domain.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>The setting, or null for a word that is not in the documentation.</returns>
    public static DynadotRenewOption? RenewOption(string word)
    {
        return RenewWords.Where(pair => string.Equals(pair.Value, word, StringComparison.Ordinal))
            .Select(pair => (DynadotRenewOption?)pair.Key)
            .FirstOrDefault();
    }

    /// <summary>Gets the word that writes a renewal setting.</summary>
    /// <param name="option">The setting.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="option"/> is not a defined value.</exception>
    public static string Word(DynadotRenewOption option)
    {
        return RenewWords.TryGetValue(option, out var word)
            ? word
            : throw new ArgumentOutOfRangeException(nameof(option), option, "Not a renewal setting.");
    }

    /// <summary>Reads the privacy word of a domain.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>The level, or null for a word that is not in the documentation.</returns>
    public static DynadotPrivacy? Privacy(string word)
    {
        return PrivacyWords.Where(pair => string.Equals(pair.Value, word, StringComparison.Ordinal))
            .Select(pair => (DynadotPrivacy?)pair.Key)
            .FirstOrDefault();
    }

    /// <summary>Gets the word that writes a privacy level.</summary>
    /// <param name="privacy">The level.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="privacy"/> is not a defined value.</exception>
    public static string Word(DynadotPrivacy privacy)
    {
        return PrivacyWords.TryGetValue(privacy, out var word)
            ? word
            : throw new ArgumentOutOfRangeException(nameof(privacy), privacy, "Not a privacy level.");
    }

    /// <summary>Reads the word of a record type.</summary>
    /// <param name="word">The word Dynadot gave.</param>
    /// <returns>The type, or null for a type the plugin cannot represent.</returns>
    public static RegistrarDnsRecordType? RecordType(string word)
    {
        return RecordWords.Where(pair => string.Equals(pair.Value, word, StringComparison.Ordinal))
            .Select(pair => (RegistrarDnsRecordType?)pair.Key)
            .FirstOrDefault();
    }

    /// <summary>Gets the word that writes a record type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The word.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The plugin cannot write records of this type.</exception>
    public static string Word(RegistrarDnsRecordType type)
    {
        return RecordWords.TryGetValue(type, out var word)
            ? word
            : throw new ArgumentOutOfRangeException(nameof(type), type, "Not a record type the plugin writes.");
    }
}
