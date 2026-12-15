using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChatServer.Protocol;

public static class MessageTypes
{
    public const string Join = "join";
    public const string JoinOk = "join_ok";
    public const string JoinError = "join_error";
    public const string Chat = "chat";
    public const string System = "system";
    public const string Users = "users";
    public const string Edit = "edit";
    public const string Delete = "delete";
    public const string History = "history";
}

public class Envelope
{
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("username")] public string? Username { get; set; }
    [JsonPropertyName("reason")] public string? Reason { get; set; }
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("sender")] public string? Sender { get; set; }
    [JsonPropertyName("text")] public string? Text { get; set; }
    [JsonPropertyName("time")] public string? Time { get; set; }
    [JsonPropertyName("list")] public List<string>? List { get; set; }
    [JsonPropertyName("messages")] public List<ChatMessageDto>? Messages { get; set; }
    [JsonPropertyName("newText")] public string? NewText { get; set; }
    [JsonPropertyName("sessionId")] public string? SessionId { get; set; }
}

public class ChatMessageDto
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("sender")] public string Sender { get; set; } = "";
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("time")] public string Time { get; set; } = "";
    [JsonPropertyName("sessionId")] public string? SessionId { get; set; }
}

public static class ProtocolJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    public static string Serialize<T>(T obj) => JsonSerializer.Serialize(obj, Options);
    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
}