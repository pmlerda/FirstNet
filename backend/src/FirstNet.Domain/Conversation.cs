namespace FirstNet.Domain;

public enum ConversationAssistant { Tpi, Course }

public sealed class Conversation
{
    private readonly List<ChatMessage> messages = [];

    public Guid OwnerId { get; }
    public ConversationAssistant Assistant { get; }
    public IReadOnlyList<ChatMessage> Messages { get; }
    public ChatMessage? CurrentQuestion { get; private set; }
    public ChatMessage? CurrentAnswer { get; private set; }

    public Conversation(Guid ownerId, ConversationAssistant assistant)
    {
        if (ownerId == Guid.Empty)
            throw new ArgumentException("El usuario de la conversación no es válido.");
        if (!Enum.IsDefined(assistant))
            throw new ArgumentException("El asistente de la conversación no es válido.");
        OwnerId = ownerId;
        Assistant = assistant;
        Messages = messages.AsReadOnly();
    }

    public ChatMessage AddQuestion(string? question)
    {
        if (CurrentAnswer is { IsComplete: false })
            throw new InvalidOperationException("La respuesta anterior todavía está en curso.");

        var userMessage = ChatMessage.CreateQuestion(question);
        CurrentQuestion = userMessage;
        CurrentAnswer = ChatMessage.StartAnswer();
        messages.Add(userMessage);
        messages.Add(CurrentAnswer);
        return userMessage;
    }

    public void AppendAnswer(string text) => AnswerInProgress().Append(text);

    public ChatMessage CompleteAnswer()
    {
        var answer = AnswerInProgress();
        answer.Complete();
        return answer;
    }

    private ChatMessage AnswerInProgress() => CurrentAnswer ??
        throw new InvalidOperationException("Primero debe existir una pregunta para responder.");
}
