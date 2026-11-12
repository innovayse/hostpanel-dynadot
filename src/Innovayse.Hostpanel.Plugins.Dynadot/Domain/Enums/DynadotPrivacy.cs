namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>The WHOIS privacy level of a domain, in the three levels the documentation gives for it.</summary>
internal enum DynadotPrivacy
{
    /// <summary>The registrant's details are public.</summary>
    Off = 1,

    /// <summary>Some of the registrant's details are hidden.</summary>
    Partial = 2,

    /// <summary>All the registrant's details are hidden.</summary>
    Full = 3,
}
