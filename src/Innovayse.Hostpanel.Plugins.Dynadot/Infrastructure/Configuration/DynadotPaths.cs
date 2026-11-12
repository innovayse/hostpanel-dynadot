using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Infrastructure.Configuration;

/// <summary>
/// The paths of the Dynadot RESTful API version 2, written once. Every value that goes into a path is a checked domain
/// name, a number made of digits or a fixed name, and is escaped anyway, so no value from the host can add a segment or
/// a query to a call.
/// </summary>
internal static class DynadotPaths
{
    /// <summary>The path of the contacts of the account.</summary>
    public const string Contacts = Root + "/contacts";

    /// <summary>The path of the account itself.</summary>
    public const string Account = Root + "/accounts/info";

    /// <summary>The start of every path of the API, with the major version.</summary>
    private const string Root = "/restful/v2";

    /// <summary>The path that lists the domains, to which one domain adds its name.</summary>
    private const string Domains = Root + "/domains/";

    /// <summary>Gets the path of one domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path.</returns>
    public static string Domain(string name)
    {
        return Domains + Uri.EscapeDataString(name);
    }

    /// <summary>Gets the path of a sub resource of one domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <param name="resource">The resource, one of the names of <see cref="DynadotResources"/>.</param>
    /// <returns>The path.</returns>
    public static string DomainResource(string name, string resource)
    {
        return Domain(name) + "/" + resource;
    }

    /// <summary>Gets the path that lists the incoming transfer orders of a domain.</summary>
    /// <param name="name">The checked domain name.</param>
    /// <returns>The path with its query.</returns>
    public static string TransferStatus(string name)
    {
        return DomainResource(name, DynadotResources.TransferStatus) + "?transfer_type=transfer_in";
    }

    /// <summary>Gets the path of one contact of the account.</summary>
    /// <param name="contactId">The id of the contact.</param>
    /// <returns>The path.</returns>
    public static string Contact(int contactId)
    {
        return Contacts + "/" + contactId.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Gets the path of an action on one transfer order.</summary>
    /// <param name="orderId">The order id, digits only.</param>
    /// <param name="action">The action, one of the names of <see cref="DynadotResources"/>.</param>
    /// <returns>The path.</returns>
    public static string Order(string orderId, string action)
    {
        return Root + "/orders/" + Uri.EscapeDataString(orderId) + "/" + action;
    }
}
