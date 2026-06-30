namespace ChatApp.Web.Services;

/// <summary>Opciones de configuración para conectarse a la API de chat.</summary>
public class ChatOptions
{
    public const string SectionName = "Chat";

    /// <summary>Clave de API (Bearer token).</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>URL del endpoint de chat/completions.</summary>
    public string Endpoint { get; set; } =
        "https://api-ap-southeast-1.modelarts-maas.com/v2/chat/completions";

    /// <summary>Modelo a utilizar.</summary>
    public string Model { get; set; } = "glm-5.2";

    /// <summary>Mensaje de sistema inicial.</summary>
    public string SystemPrompt { get; set; } = "Eres un asistente útil.";
}
