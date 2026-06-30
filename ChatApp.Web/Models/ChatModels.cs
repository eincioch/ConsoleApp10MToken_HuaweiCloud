using System.Text.Json.Serialization;

namespace ChatApp.Web.Models;

/// <summary>Mensaje individual del historial de la conversación.</summary>
public record Message(string Role, string Content);

/// <summary>Cuerpo de la petición enviada a la API de chat.</summary>
public record ChatRequest(
    string Model,
    IEnumerable<Message> Messages);

/// <summary>Respuesta devuelta por la API de chat.</summary>
public record ChatResponse(
    List<Choice>? Choices,
    Usage? Usage);

public record Choice(
    AssistantMessage? Message);

public record AssistantMessage(
    string? Role,
    string? Content);

/// <summary>Detalle del consumo de tokens devuelto por la API (campo "usage").</summary>
public record Usage(
    [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
    [property: JsonPropertyName("completion_tokens")] int CompletionTokens,
    [property: JsonPropertyName("total_tokens")] int TotalTokens);

/// <summary>Resultado de una llamada al servicio: contenido + tokens consumidos.</summary>
public record ChatResult(
    string Content,
    Usage? Usage);

/// <summary>Representa un mensaje mostrado en la interfaz del chat.</summary>
public class ChatMessage
{
    public required string Role { get; init; }
    public required string Content { get; set; }
    public DateTime Timestamp { get; init; } = DateTime.Now;

    /// <summary>Tokens consumidos por esta respuesta (solo en mensajes del asistente).</summary>
    public Usage? Usage { get; set; }

    public bool IsUser => Role == "user";
    public bool IsAssistant => Role == "assistant";
}
