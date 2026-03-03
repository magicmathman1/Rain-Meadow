using System;

namespace RainMeadow.OnlineUIComponents.Chat;

/// <summary>
/// Encapsulates all the objects that define any given chat message
/// </summary>
public struct ChatMessagePayload 
{
    /// <summary>What type the sender is (e.g., System, User...)</summary>
    public ChatMessageSenderType SenderType { get; }
    /// <summary>OnlinePlayer who sent the message, if applicable.</summary>
    public OnlinePlayer? Sender { get; }
    /// <summary>Message sent to chat log.</summary>
    public string Message;

    /// <summary>
    /// Create a message payload from the system
    /// </summary>
    /// <param name="message">Message that was sent</param>
    /// <returns></returns>
    public static ChatMessagePayload CreateSystem(string message) 
    {
        return new ChatMessagePayload(ChatMessageSenderType.System, null, message);
    }

    /// <summary>
    /// Create a message payload from a user 'sender'
    /// </summary>
    /// <param name="sender">OnlinePlayer who sent the message</param>
    /// <param name="message">Message that was sent</param>
    /// <returns></returns>
    public static ChatMessagePayload CreateUser(OnlinePlayer sender, string message) 
    {
        return new ChatMessagePayload(ChatMessageSenderType.User, sender, message);
    }
    
    private ChatMessagePayload(ChatMessageSenderType senderType, OnlinePlayer? sender, string message) 
    {
        switch (senderType)
        {
            case ChatMessageSenderType.System when sender is not null:
                RainMeadow.Warn("System message created with a sender. Discarding sender.");
                sender = null;
                break;
            case ChatMessageSenderType.User when sender is null:
                RainMeadow.Error($"User message created without a sender! Message: {message}");
                senderType = ChatMessageSenderType.System;
                message = $"[Network Error: Received a user message with no sender attached]";
                break;
            default:
                throw new InvalidOperationException($"Unknown {nameof(ChatMessageSenderType)}. value: {senderType}");
        }

        SenderType = senderType;
        Sender = sender;
        Message = message;
    }
}