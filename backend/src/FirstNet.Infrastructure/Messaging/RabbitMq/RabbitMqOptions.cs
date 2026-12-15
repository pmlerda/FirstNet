using System.Text.RegularExpressions;
namespace FirstNet.Infrastructure.Messaging.RabbitMq;

public sealed class RabbitMqOptions
{
    public string QueueName { get; set; } = "firstnet.demo.messages";
    public string FailedQueueName => QueueName + ".failed";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(QueueName) || !Regex.IsMatch(QueueName, @"\A[a-zA-Z0-9_.-]{1,100}\z"))
            throw new InvalidOperationException("Configurá Messaging:RabbitMq:QueueName con 1 a 100 letras, números, puntos, guiones o guiones bajos.");
    }
}
