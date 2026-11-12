namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>
/// What a domain's status word means for an order that is waiting to finish. A word the documentation does not give is
/// not a status at all: the reader treats the answer as unexpected.
/// </summary>
internal enum DynadotDomainStatus
{
    /// <summary>The domain is registered and active.</summary>
    Active = 1,

    /// <summary>
    /// The order failed, or the domain was cancelled, reverted, confiscated or moved out of the account, so waiting
    /// longer will not help.
    /// </summary>
    Failed = 2,
}
