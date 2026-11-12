namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>The renewal setting of a domain, in the three words the documentation gives for it.</summary>
internal enum DynadotRenewOption
{
    /// <summary>Dynadot renews the domain by itself.</summary>
    Auto = 1,

    /// <summary>Dynadot does not renew the domain.</summary>
    DoNot = 2,

    /// <summary>The setting follows the default of the account, which the plugin does not read.</summary>
    Reset = 3,
}
