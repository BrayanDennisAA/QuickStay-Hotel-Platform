namespace QuickStay.Api.Shared.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    /// <summary>Single topic exchange used for all domain events.</summary>
    public string Exchange { get; set; } = "quickstay.domain-events";
}
