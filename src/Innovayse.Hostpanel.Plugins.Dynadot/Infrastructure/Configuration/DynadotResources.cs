namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Configuration;

/// <summary>The names of the sub resources and actions of the Dynadot API that the plugin calls.</summary>
internal static class DynadotResources
{
    /// <summary>The search for the availability of a domain.</summary>
    public const string Search = "search";

    /// <summary>The registration of a domain.</summary>
    public const string Register = "register";

    /// <summary>The renewal of a domain.</summary>
    public const string Renew = "renew";

    /// <summary>The incoming transfer of a domain.</summary>
    public const string TransferIn = "transfer_in";

    /// <summary>The transfer orders of a domain.</summary>
    public const string TransferStatus = "transfer_status";

    /// <summary>The authorization code of a domain.</summary>
    public const string AuthCode = "transfer_auth_code";

    /// <summary>The nameservers of a domain.</summary>
    public const string Nameservers = "nameservers";

    /// <summary>The renewal setting of a domain.</summary>
    public const string RenewOption = "renew_option";

    /// <summary>The WHOIS privacy of a domain.</summary>
    public const string Privacy = "privacy";

    /// <summary>The registrar lock of a domain.</summary>
    public const string Lock = "domain_lock";

    /// <summary>The contacts of a domain.</summary>
    public const string DomainContacts = "contacts";

    /// <summary>The zone records of a domain.</summary>
    public const string Records = "records";

    /// <summary>The action that cancels an incoming transfer order.</summary>
    public const string CancelTransfer = "cancel_transfer";
}
