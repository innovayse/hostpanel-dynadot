namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// The names of the calls the plugin makes to Dynadot. They are the plugin's own words: they appear in log lines and in
/// the message of an exception, and they never carry a domain, a contact or a credential.
/// </summary>
internal static class DynadotOperations
{
    /// <summary>Reads one domain of the account.</summary>
    public const string GetDomain = "GetDomain";

    /// <summary>Asks whether a domain can be registered.</summary>
    public const string CheckAvailability = "CheckAvailability";

    /// <summary>Registers a domain.</summary>
    public const string Register = "Register";

    /// <summary>Renews a domain.</summary>
    public const string Renew = "Renew";

    /// <summary>Starts an incoming transfer.</summary>
    public const string TransferIn = "TransferIn";

    /// <summary>Lists the transfer orders of a domain.</summary>
    public const string GetTransfers = "GetTransfers";

    /// <summary>Cancels an incoming transfer order.</summary>
    public const string CancelTransfer = "CancelTransfer";

    /// <summary>Reads the authorization code of a domain.</summary>
    public const string GetAuthCode = "GetAuthCode";

    /// <summary>Replaces the nameservers of a domain.</summary>
    public const string SetNameservers = "SetNameservers";

    /// <summary>Changes the renewal setting of a domain.</summary>
    public const string SetRenewOption = "SetRenewOption";

    /// <summary>Changes the WHOIS privacy of a domain.</summary>
    public const string SetPrivacy = "SetPrivacy";

    /// <summary>Changes the registrar lock of a domain.</summary>
    public const string SetLock = "SetLock";

    /// <summary>Reads one contact of the account.</summary>
    public const string GetContact = "GetContact";

    /// <summary>Creates a contact in the account.</summary>
    public const string CreateContact = "CreateContact";

    /// <summary>Assigns contacts to a domain.</summary>
    public const string SetContacts = "SetContacts";

    /// <summary>Adds a record to the zone of a domain.</summary>
    public const string AddRecord = "AddRecord";

    /// <summary>Removes a record from the zone of a domain.</summary>
    public const string RemoveRecord = "RemoveRecord";

    /// <summary>Reads the account itself.</summary>
    public const string GetAccount = "GetAccount";
}
