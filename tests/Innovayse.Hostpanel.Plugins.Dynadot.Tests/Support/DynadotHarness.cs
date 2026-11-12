using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Dynadot.Application;
using Innovayse.Hostpanel.Plugins.Dynadot.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Dynadot.Tests.Support;

/// <summary>
/// The plugin wired to a fake Dynadot exactly as the host wires it, with a clock the test moves, and the connection,
/// domains and contexts the tests need. Nothing here is mocked: the plugin and its client are real.
/// </summary>
internal sealed class DynadotHarness
{
    /// <summary>The API key of the account the fake accepts. Made up.</summary>
    public const string Key = "test-key-0001";

    /// <summary>The API secret of the account the fake accepts. Made up.</summary>
    public const string Secret = "test-secret-0001";

    /// <summary>The moment the clock of the plugin shows.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 0, 0, TimeSpan.Zero);

    /// <summary>The longest a call may take in the harness; the clock must be advanced past it to miss it.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(30);

    /// <summary>Initializes a new instance of the <see cref="DynadotHarness"/> class.</summary>
    public DynadotHarness()
    {
        Time = new FakeTimeProvider(Now);
        Server = new FakeDynadotServer(Key, Secret);
        Logger = new RecordingLogger<DynadotRegistrarPlugin>();
        Plugin = new DynadotRegistrarPlugin(
            new ConfigurationBuilder().Build(),
            Logger,
            new FakeTransport(Server),
            Deadline,
            Time);
    }

    /// <summary>Gets the clock of the plugin, which shows <see cref="Now"/> until a test advances it.</summary>
    public FakeTimeProvider Time { get; }

    /// <summary>Gets the fake Dynadot.</summary>
    public FakeDynadotServer Server { get; }

    /// <summary>Gets the logger the plugin writes to.</summary>
    public RecordingLogger<DynadotRegistrarPlugin> Logger { get; }

    /// <summary>Gets the plugin under test.</summary>
    public DynadotRegistrarPlugin Plugin { get; }

    /// <summary>Builds the account the way the host hands it over.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <returns>The connection.</returns>
    public RegistrarConnection Connection(bool testMode = false)
    {
        return new RegistrarConnection(Key, Secret, null, null, testMode);
    }

    /// <summary>Builds the account in the checked form the client works with.</summary>
    /// <param name="testMode">Whether the test environment was asked for.</param>
    /// <returns>The checked connection.</returns>
    /// <exception cref="InvalidOperationException">
    /// The test account is not usable, which would be a fault of the test.
    /// </exception>
    public static DynadotConnection CheckedConnection(bool testMode = false)
    {
        return DynadotConnection.TryCreate(new RegistrarConnection(Key, Secret, null, null, testMode))
            ?? throw new InvalidOperationException("The test account is not usable.");
    }

    /// <summary>Builds a domain the way the host names it.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain, with the name as its reference.</returns>
    public RegistrarDomain DomainOf(string name)
    {
        return new RegistrarDomain(name, name);
    }

    /// <summary>Builds the context of an operation on one domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public RegistrarDomainContext ContextOf(string name)
    {
        return new RegistrarDomainContext(Connection(), DomainOf(name));
    }

    /// <summary>Builds the contact the tests register and transfer with. Made up.</summary>
    /// <returns>The contact, with its phone number in registry form.</returns>
    public static RegistrarContact Contact()
    {
        return new RegistrarContact(
            "Jane",
            "Doe",
            "Example Ltd",
            "jane.doe@example.test",
            "+1.5550100123",
            "1 Example Street",
            null,
            "Springfield",
            "CA",
            "90210",
            "US");
    }

    /// <summary>Builds the registrant contact a held domain starts with, as Dynadot writes it.</summary>
    /// <returns>The contact. Made up.</returns>
    private static JsonNode HeldContact()
    {
        return new JsonObject
        {
            ["name"] = "Max Mustermann",
            ["email"] = "max@example.test",
            ["phone_number"] = "5550100456",
            ["phone_cc"] = "49",
            ["address1"] = "2 Sample Road",
            ["city"] = "Berlin",
            ["zip"] = "10115",
            ["country"] = "DE",
        };
    }

    /// <summary>Puts a domain in the account.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="setup">Changes the domain before it is stored, or null.</param>
    /// <returns>The domain, which the test may change further.</returns>
    public FakeDomain Hold(string name, Action<FakeDomain>? setup = null)
    {
        var domain = new FakeDomain { RegistrantContactId = Server.AddContact(HeldContact()) };
        setup?.Invoke(domain);
        Server.AddDomain(name, domain);
        return domain;
    }
}
