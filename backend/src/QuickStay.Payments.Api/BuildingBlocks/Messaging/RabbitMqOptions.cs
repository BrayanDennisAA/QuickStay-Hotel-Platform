namespace QuickStay.Payments.Api.BuildingBlocks.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    /// <summary>
    /// Same exchange name as the monolith and every other service -
    /// this is the actual integration contract between services now,
    /// so it must match exactly across all of them.
    /// </summary>
    public string Exchange { get; set; } = "quickstay.domain-events";
}
