using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ChatApp.Web.Models;
using Microsoft.Extensions.Options;

namespace ChatApp.Web.Services;

/// <summary>Servicio que envía la conversación a la API y devuelve la respuesta del asistente.</summary>
public class ChatService
{
    private readonly HttpClient _httpClient;
    private readonly ChatOptions _options;
    private readonly ILogger<ChatService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ChatService(
        HttpClient httpClient,
        IOptions<ChatOptions> options,
        ILogger<ChatService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Envía el historial de la conversación a la API y devuelve la respuesta del asistente
    /// junto con el detalle de tokens consumidos.
    /// </summary>
    public async Task<ChatResult> SendMessageAsync(
        IEnumerable<ChatMessage> history,
        CancellationToken cancellationToken = default)
    {
        var messages = new List<Message>
        {
            new("system", _options.SystemPrompt)
        };

        messages.AddRange(history.Select(m => new Message(m.Role, m.Content)));

        var request = new ChatRequest(_options.Model, messages);

        var json = JsonSerializer.Serialize(request, JsonOptions);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        try
        {
            using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Error de la API ({StatusCode}): {Body}",
                    response.StatusCode, responseJson);
                return new ChatResult(
                    $"⚠️ Error al contactar el servicio ({(int)response.StatusCode}).", null);
            }

            var result = JsonSerializer.Deserialize<ChatResponse>(responseJson, JsonOptions);

            var content = result?.Choices?.FirstOrDefault()?.Message?.Content;
            var usage = result?.Usage;

            if (usage is not null)
            {
                _logger.LogInformation(
                    "Tokens — prompt: {Prompt}, completion: {Completion}, total: {Total}",
                    usage.PromptTokens, usage.CompletionTokens, usage.TotalTokens);
            }

            return string.IsNullOrWhiteSpace(content)
                ? new ChatResult("⚠️ No se recibió respuesta del asistente.", usage)
                : new ChatResult(content, usage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallo al enviar el mensaje al servicio de chat.");
            return new ChatResult(
                "⚠️ Ocurrió un error al procesar tu solicitud. Inténtalo de nuevo.", null);
        }
    }
}
