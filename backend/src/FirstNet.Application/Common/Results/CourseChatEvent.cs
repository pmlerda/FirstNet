namespace FirstNet.Application.Common.Results;

public abstract record CourseChatEvent;
public sealed record CourseChatText(string Text) : CourseChatEvent;
public sealed record CourseChatCompleted(string Provider, string InteractionId, string ConversationToken) : CourseChatEvent;
