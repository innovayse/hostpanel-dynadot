namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain;

/// <summary>
/// What the plugin does with the attributes a top level domain's registry asks for beyond the contact. The RESTful
/// documentation of Dynadot gives no place in the register, transfer or contact body for registry specific values, so
/// the plugin cannot send them, and an order that carries some is refused instead of being registered without them.
/// </summary>
internal static class DynadotExtendedAttributes
{
    /// <summary>Tells whether an order can go to Dynadot without losing any of its extended attributes.</summary>
    /// <param name="attributes">
    /// The attributes the host sent, by the registry's own key. Personal data: read here and never written anywhere.
    /// </param>
    /// <returns>True when there are none, so nothing is dropped; false when the plugin cannot send them.</returns>
    public static bool CanBeSent(IReadOnlyDictionary<string, string> attributes)
    {
        return attributes.Count == 0;
    }
}
