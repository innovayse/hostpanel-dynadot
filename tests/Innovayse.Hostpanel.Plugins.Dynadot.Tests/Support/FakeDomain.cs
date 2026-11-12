namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

/// <summary>A domain the fake Dynadot holds for the account.</summary>
internal sealed class FakeDomain
{
    /// <summary>Gets or sets the status word, as Dynadot writes it.</summary>
    public string Status { get; set; } = "active";

    /// <summary>Gets or sets the moment the registration ends.</summary>
    public DateTimeOffset Expires { get; set; } = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Gets or sets the renewal word.</summary>
    public string RenewOption { get; set; } = "donot";

    /// <summary>Gets or sets the privacy word.</summary>
    public string Privacy { get; set; } = "off";

    /// <summary>Gets or sets a value that says whether the registrar lock is on.</summary>
    public bool Locked { get; set; } = true;

    /// <summary>Gets or sets the word that says who serves the zone.</summary>
    public string GlueType { get; set; } = "dns";

    /// <summary>Gets or sets the nameservers.</summary>
    public List<string> Nameservers { get; set; } = ["ns1.dynadot-test.example", "ns2.dynadot-test.example"];

    /// <summary>Gets or sets the records of the apex: type, first value and second value.</summary>
    public List<(string Type, string Value1, string? Value2)> MainRecords { get; set; } = [];

    /// <summary>Gets or sets the records of the sub hosts: sub host, type, first value and second value.</summary>
    public List<(string Host, string Type, string Value1, string? Value2)> SubRecords { get; set; } = [];

    /// <summary>Gets or sets the time to live of the zone, in seconds.</summary>
    public int Ttl { get; set; } = 300;

    /// <summary>Gets or sets a value that says whether an earlier renewal order of the domain is queued.</summary>
    public bool RenewalQueued { get; set; }

    /// <summary>Gets or sets the id of the registrant contact.</summary>
    public int RegistrantContactId { get; set; }

    /// <summary>Gets or sets the authorization code.</summary>
    public string AuthCode { get; set; } = "AUTH-CODE-1234";
}
