using FirstNet.Domain;
using Xunit;

namespace FirstNet.UnitTests;

public sealed class ConversationTests
{
    [Theory]
    [InlineData(ConversationAssistant.Tpi)]
    [InlineData(ConversationAssistant.Course)]
    public void Conversation_belongs_to_a_user_and_an_assistant(ConversationAssistant assistant)
    {
        var owner = Guid.NewGuid();
        var conversation = new Conversation(owner, assistant);
        Assert.Equal(owner, conversation.OwnerId);
        Assert.Equal(assistant, conversation.Assistant);
        Assert.Empty(conversation.Messages);
    }

    [Fact]
    public void Invalid_owner_or_assistant_cannot_create_a_conversation()
    {
        Assert.Throws<ArgumentException>(() => new Conversation(Guid.Empty, ConversationAssistant.Tpi));
        Assert.Throws<ArgumentException>(() => new Conversation(Guid.NewGuid(), (ConversationAssistant)100));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Invalid_question_does_not_add_messages(string? question)
    {
        var conversation = Create();
        Assert.Throws<ArgumentException>(() => conversation.AddQuestion(question));
        Assert.Empty(conversation.Messages);
    }

    [Fact]
    public void Oversized_question_is_rejected_before_trimming()
    {
        var conversation = Create();
        Assert.Throws<ArgumentException>(() => conversation.AddQuestion(new string(' ', ChatMessage.MaxQuestionLength) + "x"));
        Assert.Empty(conversation.Messages);
    }

    [Fact]
    public void Question_starts_an_answer_without_presenting_it_as_completed()
    {
        var conversation = Create();
        var question = conversation.AddQuestion("  ¿Qué es un actor?  ");
        Assert.Equal("¿Qué es un actor?", question.Text);
        Assert.Equal(ChatMessageRole.User, question.Role);
        Assert.True(question.IsComplete);
        Assert.Equal(ChatMessageRole.Assistant, conversation.CurrentAnswer!.Role);
        Assert.False(conversation.CurrentAnswer.IsComplete);
        Assert.Equal(2, conversation.Messages.Count);
    }

    [Fact]
    public void Answer_cannot_exist_before_a_question()
    {
        var conversation = Create();
        Assert.Throws<InvalidOperationException>(() => conversation.AppendAnswer("Respuesta"));
        Assert.Throws<InvalidOperationException>(() => conversation.CompleteAnswer());
        Assert.Empty(conversation.Messages);
    }

    [Fact]
    public void Partial_text_is_preserved_and_only_completion_closes_the_turn()
    {
        var conversation = Create();
        conversation.AddQuestion("Pregunta");
        conversation.AppendAnswer("Un actor ");
        conversation.AppendAnswer("interactúa con el sistema.");
        Assert.Equal("Un actor interactúa con el sistema.", conversation.CurrentAnswer!.Text);
        Assert.False(conversation.CurrentAnswer.IsComplete);
        Assert.Throws<InvalidOperationException>(() => conversation.AddQuestion("Otra pregunta"));

        var answer = conversation.CompleteAnswer();
        Assert.True(answer.IsComplete);
        Assert.Throws<InvalidOperationException>(() => conversation.AppendAnswer("Texto tardío"));
        Assert.Throws<InvalidOperationException>(() => conversation.CompleteAnswer());
        conversation.AddQuestion("Otra pregunta");
        Assert.Equal(4, conversation.Messages.Count);
        Assert.Equal("Un actor interactúa con el sistema.", answer.Text);
        Assert.False(conversation.CurrentAnswer!.IsComplete);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n ")]
    public void Empty_or_whitespace_answer_cannot_complete_a_turn(string text)
    {
        var conversation = Create();
        conversation.AddQuestion("Pregunta");
        conversation.AppendAnswer(text);
        Assert.Throws<InvalidOperationException>(() => conversation.CompleteAnswer());
        Assert.False(conversation.CurrentAnswer!.IsComplete);
        conversation.AppendAnswer("Respuesta válida");
        Assert.True(conversation.CompleteAnswer().IsComplete);
    }

    [Fact]
    public void Size_limit_rejects_a_chunk_without_corrupting_the_partial_answer()
    {
        var conversation = Create();
        conversation.AddQuestion("Pregunta");
        conversation.AppendAnswer("Texto previo");
        Assert.Throws<InvalidOperationException>(() => conversation.AppendAnswer(new string('x', ChatMessage.MaxAnswerLength)));
        Assert.Equal("Texto previo", conversation.CurrentAnswer!.Text);
        Assert.False(conversation.CurrentAnswer.IsComplete);
        Assert.True(conversation.CompleteAnswer().IsComplete);
    }

    [Fact]
    public void Independent_conversations_do_not_share_partial_messages()
    {
        var first = Create();
        var second = Create();
        first.AddQuestion("Primera pregunta");
        first.AppendAnswer("Respuesta parcial");
        Assert.Empty(second.Messages);
        Assert.Null(second.CurrentAnswer);
    }

    private static Conversation Create() => new(Guid.NewGuid(), ConversationAssistant.Course);
}
