namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>The limits the plugin applies itself, so a bad input is refused before anything is sent.</summary>
internal static class DynadotLimits
{
    /// <summary>The shortest name, label, credential or sentence the plugin accepts.</summary>
    public const int MinLength = 1;

    /// <summary>The fewest years a registration or a renewal may cover.</summary>
    public const int MinYears = 1;

    /// <summary>
    /// The most years a registration or a renewal may cover. The price list shows ten for a common domain; a top level
    /// domain that sells fewer is refused by Dynadot, which the plugin reports as an invalid request.
    /// </summary>
    public const int MaxYears = 10;

    /// <summary>
    /// The years an incoming transfer renews the domain for. The documentation says the duration of a transfer can only
    /// be 1, and the transfer contract carries no period.
    /// </summary>
    public const int TransferYears = 1;

    /// <summary>The most nameservers a domain may have.</summary>
    public const int MaxNameservers = 13;

    /// <summary>The longest domain name, in characters, without a trailing dot.</summary>
    public const int MaxNameLength = 253;

    /// <summary>The longest label of a domain name, in characters.</summary>
    public const int MaxLabelLength = 63;

    /// <summary>The longest key or secret the plugin accepts, in characters.</summary>
    public const int MaxCredentialLength = 128;

    /// <summary>The most bytes of one answer the plugin reads; a longer answer is not Dynadot's.</summary>
    public const int MaxResponseBytes = 4 * 1024 * 1024;

    /// <summary>The highest priority of a mail exchanger record.</summary>
    public const int MaxPriority = 65535;

    /// <summary>The longest a whole call may take, from the request to the last byte of the answer.</summary>
    public static readonly TimeSpan ResponseDeadline = TimeSpan.FromSeconds(30);
}
