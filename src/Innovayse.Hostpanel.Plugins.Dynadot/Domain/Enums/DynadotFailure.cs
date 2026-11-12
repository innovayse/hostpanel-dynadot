namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>
/// Why a call was refused, decided from a status the documentation gives for a refusal (401, 402) or, where the status
/// is not enough, from a whole sentence the documentation gives. Dynadot's error has no code of its own, only that
/// sentence. Values start at 1; 0 is not a failure.
/// </summary>
internal enum DynadotFailure
{
    /// <summary>The account does not hold the domain, the order or the contact the call is about.</summary>
    NotFound = 1,

    /// <summary>The domain cannot be registered: it is taken, or a premium name the plugin does not sell.</summary>
    DomainUnavailable = 2,

    /// <summary>A contact field was rejected.</summary>
    ContactInvalid = 3,

    /// <summary>A nameserver was rejected.</summary>
    NameserverInvalid = 4,

    /// <summary>The account has too little balance for the order.</summary>
    InsufficientFunds = 5,

    /// <summary>The key is unknown, or the account is not allowed to do this.</summary>
    AccessDenied = 6,

    /// <summary>An order for the same work exists already and may still be carried out.</summary>
    OrderExists = 7,
}
