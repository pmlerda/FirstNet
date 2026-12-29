using System.Text;

namespace FirstNet.Domain;

public enum ChatMessageRole { User, Assistant }

public sealed class ChatMessage
{
    public const int MaxQuestionLength = 2000;
    public const int MaxAnswerLength = 65536;

    private readonly StringBuilder text;

    public ChatMessageRole Role { get; }
    public string Text => text.ToString();
    public bool IsComplete { get; private set; }

    private ChatMessage(ChatMessageRole role, string content, bool isComplete)
    {
        Role = role;
        text = new StringBuilder(content);
        IsComplete = isComplete;
    }

    internal static ChatMessage CreateQuestion(string? question)
    {
        if (string.IsNullOrWhiteSpace(question) || question.Length > MaxQuestionLength)
            throw new ArgumentException("Escribí una consulta de entre 1 y 2000 caracteres.");
        return new ChatMessage(ChatMessageRole.User, question.Trim(), isComplete: true);
    }

    internal static ChatMessage StartAnswer() => new(ChatMessageRole.Assistant, "", isComplete: false);

    internal void Append(string content)
    {
        EnsureAnswerInProgress();
        if (content is null || content.Length > MaxAnswerLength - text.Length)
            throw new InvalidOperationException("La respuesta del asistente no es válida o excede el tamaño permitido.");
        text.Append(content);
    }

    internal void Complete()
    {
        EnsureAnswerInProgress();
        if (string.IsNullOrWhiteSpace(Text))
            throw new InvalidOperationException("La respuesta del asistente no puede estar vacía.");
        IsComplete = true;
    }

    private void EnsureAnswerInProgress()
    {
        if (Role != ChatMessageRole.Assistant || IsComplete)
            throw new InvalidOperationException("Solo se puede modificar una respuesta en curso.");
    }
}
