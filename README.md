# 💬 ChatApp.Web — Asistente IA con Huawei Cloud ModelArts (MaaS)

Aplicación web de **chat conversacional** construida con **Blazor Web (.NET 10)** que se conecta al servicio **Model-as-a-Service (MaaS)** de **Huawei Cloud ModelArts** usando el modelo **GLM**.

Originalmente este proyecto nació como una aplicación de **consola** (`ConsoleApp10MToken_HuaweiCloud`) que realizaba una única llamada a la API. Posteriormente fue **modernizado** a una experiencia web interactiva tipo chat para usuarios finales.

---

## 📑 Tabla de contenidos

- [Características](#-características)
- [Arquitectura](#-arquitectura)
- [Flujo de una conversación](#-flujo-de-una-conversación)
- [Integración con Huawei Cloud ModelArts (MaaS)](#-integración-con-huawei-cloud-modelarts-maas)
- [Estructura del proyecto](#-estructura-del-proyecto)
- [Requisitos previos](#-requisitos-previos)
- [Configuración](#-configuración)
- [Cómo ejecutar](#-cómo-ejecutar)
- [Seguridad de la API Key](#-seguridad-de-la-api-key)
- [Solución de problemas](#-solución-de-problemas)
- [Roadmap / Próximos pasos](#-roadmap--próximos-pasos)

---

## ✨ Características

- 💬 Interfaz de chat moderna con burbujas diferenciadas (usuario / asistente).
- 🧠 **Memoria de conversación**: se envía todo el historial, por lo que la IA mantiene el contexto.
- ⌨️ **Enter** envía el mensaje, **Shift + Enter** inserta un salto de línea.
- ⏳ Indicador animado de *"escribiendo…"* mientras se espera la respuesta.
- 🗑️ Botón para limpiar / reiniciar la conversación.
- � **Contador de tokens** en tiempo real: por mensaje (con desglose entrada/salida) y acumulado de la sesión.
- �📱 Diseño responsive (adaptado a móvil y escritorio).
- 🛡️ Manejo de errores robusto y *logging* de las peticiones HTTP.
- 🔒 La API Key se gestiona vía configuración (no está embebida en el código).

---

## 🏗️ Arquitectura

La aplicación usa **Blazor Server (Interactive Server)**: la interfaz se renderiza en el servidor y se sincroniza con el navegador mediante una conexión **SignalR** (WebSocket). El servidor es quien llama a la API de Huawei.

```mermaid
graph TB
    subgraph Cliente["🌐 Navegador del usuario"]
        UI["Componente Chat.razor<br/>(burbujas, input, scroll)"]
    end

    subgraph Servidor["🖥️ Servidor Blazor (.NET 10)"]
        Circuit["Circuito SignalR<br/>(estado interactivo)"]
        Service["ChatService<br/>(lógica de negocio)"]
        Options["ChatOptions<br/>(API key, modelo, endpoint)"]
        Http["HttpClient tipado"]
    end

    subgraph Huawei["☁️ Huawei Cloud ModelArts (MaaS)"]
        API["Endpoint /v2/chat/completions"]
        Model["Modelo GLM"]
    end

    UI <-->|WebSocket / SignalR| Circuit
    Circuit --> Service
    Service --> Options
    Service --> Http
    Http -->|HTTPS + Bearer Token| API
    API --> Model
    Model -->|JSON respuesta| API
    API -->|HTTP 200| Http
```

### Componentes clave

| Componente | Responsabilidad |
|------------|-----------------|
| `Chat.razor` | UI interactiva del chat (render, eventos de teclado, scroll). |
| `Chat.razor.css` | Estilos aislados (CSS scoped) del componente. |
| `ChatService` | Construye la petición, llama a la API, deserializa la respuesta (incluido `usage`) y gestiona errores. |
| `ChatOptions` | Opciones de configuración (API key, endpoint, modelo, *system prompt*). |
| `ChatModels.cs` | Modelos de datos (`Message`, `ChatRequest`, `ChatResponse`, `Usage`, `ChatResult`, `ChatMessage`). |
| `chat.js` | Función JS de auto-scroll al final de los mensajes. |
| `Program.cs` | Registro de servicios (DI), `HttpClient` tipado y configuración. |

---

## 🔄 Flujo de una conversación

Secuencia completa desde que el usuario escribe un mensaje hasta que recibe la respuesta de la IA:

```mermaid
sequenceDiagram
    actor U as 👤 Usuario
    participant UI as Chat.razor
    participant JS as chat.js
    participant S as ChatService
    participant H as HttpClient
    participant API as Huawei MaaS API

    U->>UI: Escribe mensaje + Enter
    UI->>UI: Agrega mensaje al historial<br/>(role = "user")
    UI->>UI: _isLoading = true<br/>(muestra "escribiendo…")
    UI->>JS: chatScrollToBottom()
    UI->>S: SendMessageAsync(historial)

    S->>S: Construye lista de mensajes<br/>(system + historial completo)
    S->>S: Serializa a JSON (camelCase)
    S->>H: POST con Bearer Token
    H->>API: HTTPS /v2/chat/completions

    API->>API: Procesa con modelo GLM
    API-->>H: HTTP 200 + JSON
    H-->>S: responseJson
    S->>S: Deserializa ChatResponse
    S-->>UI: content (respuesta del asistente)

    UI->>UI: Agrega respuesta al historial<br/>(role = "assistant")
    UI->>UI: _isLoading = false
    UI->>JS: chatScrollToBottom()
    UI-->>U: Muestra respuesta en pantalla
```

### Manejo de errores

El `ChatService` captura cualquier fallo (timeout, error HTTP, JSON inválido) y devuelve un mensaje amigable al usuario en lugar de romper la aplicación:

```mermaid
flowchart TD
    Start([SendMessageAsync]) --> Try{Petición HTTP}
    Try -->|Status 200| Parse[Deserializa respuesta]
    Try -->|Status != 200| LogErr[Log error + status]
    Try -->|Excepción / Timeout| Catch[Captura excepción]

    Parse --> Valid{¿Contenido válido?}
    Valid -->|Sí| Ok([Devuelve respuesta IA])
    Valid -->|No| Empty(["⚠️ No se recibió respuesta"])

    LogErr --> ErrMsg(["⚠️ Error al contactar el servicio (código)"])
    Catch --> Log[Log de la excepción]
    Log --> ErrGen(["⚠️ Ocurrió un error, inténtalo de nuevo"])
```

---

## ☁️ Integración con Huawei Cloud ModelArts (MaaS)

Huawei Cloud ofrece **Model-as-a-Service (MaaS)** dentro de **ModelArts Studio**, que expone modelos de lenguaje (como **GLM-5.2**) mediante una API **compatible con el estándar de OpenAI**. Esto permite consumirlos con cualquier cliente HTTP usando autenticación **Bearer Token (API Key)**.

> 📚 Documentación oficial: [Calling Large Model APIs for the First Time](https://support.huaweicloud.com/intl/en-us/qs-maas/qs-maas-0001.html) · [API Call Specifications](https://support.huaweicloud.com/intl/en-us/model-call-maas/model-call-017.html)

### Pasos previos en la consola de Huawei Cloud

```mermaid
flowchart TD
    A["1. Registrar Huawei ID<br/>y habilitar Huawei Cloud"] --> B["2. Autorizar agencia de ModelArts<br/>(agency authorization)"]
    B --> C["3. Crear API Key<br/>(consola → API Keys)"]
    C --> D["4. Suscribirse al modelo GLM-5.2<br/>(Model Inference → Real-time inference)"]
    D --> E["5. Llamar a la API<br/>(Bearer Token)"]
```

> ⏱️ Tras crear la **API Key**, esta tarda **unos minutos** en activarse.
> ⚠️ La suscripción a modelos *built-in* (como GLM-5.2) está disponible en la región **CN-Hong Kong**; el cobro es **por uso real** (no se generan gastos si no se usa).

### Endpoints disponibles (formatos de API)

Huawei MaaS expone **varios formatos compatibles** sobre el mismo modelo:

| Formato | Ruta del endpoint | Uso |
|---------|-------------------|-----|
| **MaaS Standard V2** | `/v2/chat/completions` | El que usa este proyecto. |
| **MaaS Standard V1** | `/v1/chat/completions` | Versión anterior. |
| **OpenAI-compatible** | `/openai/v1` | Para usar con el SDK oficial de OpenAI. |
| **Anthropic-compatible** | (Anthropic) | Para clientes estilo Claude. |

### Parámetros del servicio

| Parámetro | Valor usado en el proyecto | Notas |
|-----------|----------------------------|-------|
| **Región** | `ap-southeast-1` (Asia Pacífico / Singapur) | Definida en la URL del endpoint. |
| **Endpoint** | `https://api-ap-southeast-1.modelarts-maas.com/v2/chat/completions` | API estándar MaaS V2. |
| **Modelo** | `glm-5.2` | Modelo GLM-5.2 (desarrollado por Z.ai), *built-in* en MaaS. |
| **Autenticación** | `Authorization: Bearer <API_KEY>` | API Key generada en la consola de Huawei. |
| **Formato** | `Content-Type: application/json` | Cuerpo JSON estilo OpenAI. |
| **Facturación** | Por uso real (*pay-as-you-go*) | El nombre del proyecto (*10MToken*) sugiere un paquete de **10M tokens**. |

### Estructura de la petición (Request)

```json
{
  "model": "glm-5.2",
  "messages": [
    { "role": "system", "content": "Eres un asistente útil." },
    { "role": "user",   "content": "Preséntate." }
  ]
}
```

### Estructura de la respuesta (Response)

```json
{
  "choices": [
    {
      "message": {
        "role": "assistant",
        "content": "¡Hola! ¿Cómo puedo ayudarte hoy?"
      }
    }
  ],
  "usage": {
    "prompt_tokens": 24,
    "completion_tokens": 58,
    "total_tokens": 82
  }
}
```

### Ejemplo equivalente con `curl`

```bash
curl -X POST "https://api-ap-southeast-1.modelarts-maas.com/v2/chat/completions" \
  -H "Authorization: Bearer <TU_API_KEY>" \
  -H "Content-Type: application/json" \
  -d '{
        "model": "glm-5.2",
        "messages": [
          { "role": "system", "content": "Eres un asistente útil." },
          { "role": "user",   "content": "Preséntate." }
        ]
      }'
```

### Ejemplos oficiales en otros lenguajes

**Python (requests):**

```python
import requests, json

url = "https://api-ap-southeast-1.modelarts-maas.com/v2/chat/completions"
api_key = "MAAS_API_KEY"  # Reemplaza con tu API Key

headers = {
    "Content-Type": "application/json",
    "Authorization": f"Bearer {api_key}",
}
data = {
    "model": "glm-5.2",
    "messages": [
        {"role": "system", "content": "You are a helpful assistant."},
        {"role": "user", "content": "Introduce yourself."},
    ],
}
response = requests.post(url, headers=headers, data=json.dumps(data))
print(response.status_code)
print(response.text)
```

**OpenAI Python SDK (endpoint compatible):**

```python
from openai import OpenAI

client = OpenAI(
    api_key="MAAS_API_KEY",
    base_url="https://api-ap-southeast-1.modelarts-maas.com/openai/v1",
)
response = client.chat.completions.create(
    model="glm-5.2",
    messages=[
        {"role": "system", "content": "You are a helpful assistant"},
        {"role": "user", "content": "Introduce yourself."},
    ],
)
print(response.choices[0].message.content)
print(response.usage)  # 👈 Aquí vienen los tokens consumidos
```

---

## 🔢 Conteo de tokens: ¿cuántos consumo y cuántos me quedan?

Esta es una pregunta importante. Hay que distinguir **dos cosas diferentes**:

```mermaid
flowchart LR
    subgraph A["✅ SÍ se puede en la app"]
        A1["Tokens consumidos<br/>POR petición"]
    end
    subgraph B["❌ NO viene en la API de chat"]
        B1["Tokens restantes<br/>del paquete (saldo)"]
    end
    A1 -->|campo usage| Resp["Respuesta JSON"]
    B1 -->|solo en consola| Console["Consola Huawei Cloud"]
```

### 1️⃣ Tokens consumidos por petición → **SÍ, vienen en la respuesta**

La API compatible con OpenAI devuelve un objeto **`usage`** en cada respuesta con el detalle de tokens. Este es el desglose estándar:

```json
{
  "choices": [ { "message": { "role": "assistant", "content": "..." } } ],
  "usage": {
    "prompt_tokens": 24,
    "completion_tokens": 58,
    "total_tokens": 82
  }
}
```

| Campo | Significado |
|-------|-------------|
| `prompt_tokens` | Tokens de **entrada** (lo que envías: system + historial + pregunta). |
| `completion_tokens` | Tokens de **salida** (la respuesta del asistente). |
| `total_tokens` | **Suma** de entrada + salida (lo que se descuenta de tu paquete). |

> 💡 Sumando `total_tokens` de cada petición a lo largo de la sesión puedes llevar un **contador acumulado** dentro de la app. ⚠️ Importante: como enviamos **todo el historial** en cada mensaje, los `prompt_tokens` **crecen** conforme la conversación avanza.

> 🌊 En modo **streaming** (`stream: true`), añade `"stream_options": { "include_usage": true }` para que el último *chunk* incluya el objeto `usage`.

### 2️⃣ Tokens restantes del paquete (saldo) → **NO viene en la API de chat**

La API de `chat/completions` **no devuelve** el saldo restante de tu paquete de 10M tokens. Para consultar **cuántos te quedan** debes usar:

- 📊 **Consola de Huawei Cloud** → *ModelArts Studio (MaaS)* → **Calling Statistics & Performance Monitoring**: muestra estadísticas de llamadas y consumo.
- 💰 **Billing Center** (Centro de facturación) → consumo del paquete de recursos / *resource package*.
- 🧾 La sección **Model Service Billing** documenta cómo se factura.

> 🔗 [Calling Statistics & Performance Monitoring](https://support.huaweicloud.com/intl/en-us/maas/index.html) · [Model Service Billing](https://support.huaweicloud.com/intl/en-us/price-maas/price-maas-0001.html)

### ✅ Implementación en esta app

El contador de tokens **ya está implementado** en la aplicación:

1. ✅ Bajo cada respuesta del asistente se muestra `🔢 N tokens`, con un *tooltip* que detalla **entrada / salida** (`prompt_tokens` / `completion_tokens`).
2. ✅ En el encabezado se muestra el **total acumulado de la sesión** (`🔢 N tokens`), que se reinicia al pulsar **Limpiar**.
3. ℹ️ El **saldo restante** del paquete (10M) debe consultarse en la **consola de Huawei** (no está disponible en tiempo real desde el chat).

> 🛠️ **Detalle técnico:** la API devuelve los campos en *snake_case* (`prompt_tokens`, `completion_tokens`, `total_tokens`). En el modelo `Usage` se mapean con `[JsonPropertyName("...")]` para deserializarlos correctamente.

#### Flujo del conteo en la app

```mermaid
sequenceDiagram
    participant API as Huawei MaaS API
    participant S as ChatService
    participant UI as Chat.razor

    API-->>S: JSON con "usage"
    S->>S: Deserializa Usage<br/>(prompt/completion/total)
    S-->>UI: ChatResult(content, usage)
    UI->>UI: Muestra tokens en la burbuja
    UI->>UI: _sessionTokens += total_tokens
    UI->>UI: Actualiza badge del header
```

---

## 📂 Estructura del proyecto

```text
ConsoleApp10MToken_HuaweiCloud/
│
├── ConsoleApp10MToken_HuaweiCloud.slnx        # Solución (.slnx)
├── README.md                                  # 📄 Este archivo
│
├── ConsoleApp10MToken_HuaweiCloud/            # 🧪 Proyecto consola original (POC)
│   ├── Program.cs                             # Llamada única a la API
│   └── ConsoleApp10MToken_HuaweiCloud.csproj
│
└── ChatApp.Web/                               # 💬 Aplicación web Blazor
    ├── Program.cs                             # Arranque + DI + HttpClient
    ├── appsettings.json                       # Config base (sin secretos)
    ├── appsettings.Development.json           # API Key local (NO commitear)
    │
    ├── Models/
    │   └── ChatModels.cs                      # Modelos de datos
    │
    ├── Services/
    │   ├── ChatOptions.cs                     # Opciones de configuración
    │   └── ChatService.cs                     # Cliente del servicio de chat
    │
    ├── Components/
    │   ├── App.razor                          # Documento HTML raíz
    │   ├── Routes.razor                       # Enrutador
    │   ├── Layout/                            # Layout y menú de navegación
    │   └── Pages/
    │       ├── Chat.razor                     # 💬 Página principal del chat
    │       └── Chat.razor.css                 # Estilos del chat
    │
    └── wwwroot/
        └── js/chat.js                         # Auto-scroll del chat
```

```mermaid
graph LR
    SLN[".slnx Solución"] --> Console["ConsoleApp10MToken<br/>(POC consola)"]
    SLN --> Web["ChatApp.Web<br/>(app Blazor)"]

    Web --> Prog["Program.cs"]
    Web --> Comp["Components"]
    Web --> Serv["Services"]
    Web --> Mod["Models"]

    Comp --> Chat["Chat.razor"]
    Serv --> CS["ChatService"]
    Serv --> CO["ChatOptions"]
    Mod --> CM["ChatModels"]
```

---

## ✅ Requisitos previos

- [.NET SDK 10.0](https://dotnet.microsoft.com/download) o superior.
- Una **API Key** válida de Huawei Cloud ModelArts MaaS.
- Acceso a internet hacia el endpoint de Huawei (`*.modelarts-maas.com`).
- (Opcional) Visual Studio 2022/2026 o VS Code con la extensión de C#.

Verifica tu versión de .NET:

```powershell
dotnet --version
# Debe mostrar 10.0.x o superior
```

---

## ⚙️ Configuración

La configuración del chat vive en la sección `Chat` de los archivos `appsettings`:

```json
{
  "Chat": {
    "ApiKey": "",
    "Endpoint": "https://api-ap-southeast-1.modelarts-maas.com/v2/chat/completions",
    "Model": "glm-5.2",
    "SystemPrompt": "Eres un asistente útil."
  }
}
```

| Clave | Descripción |
|-------|-------------|
| `ApiKey` | Token Bearer de Huawei. **Déjalo vacío en `appsettings.json`**. |
| `Endpoint` | URL del endpoint `chat/completions`. |
| `Model` | Identificador del modelo desplegado. |
| `SystemPrompt` | Instrucción de sistema que define la personalidad del asistente. |

> ⚠️ **Importante:** la `ApiKey` real debe ir en `appsettings.Development.json`, en **variables de entorno**, o en **User Secrets** — nunca en `appsettings.json` versionado.

---

## ▶️ Cómo ejecutar

Desde la carpeta del proyecto web:

```powershell
cd ChatApp.Web
dotnet run
```

Luego abre en el navegador:

```text
http://localhost:5085
```

El chat es la **página de inicio** (`/`). También está disponible en `/chat`.

```mermaid
flowchart LR
    A["dotnet run"] --> B["Servidor en<br/>http://localhost:5085"]
    B --> C["Navegador abre /"]
    C --> D["💬 Chat listo para usar"]
```

---

## 🔒 Seguridad de la API Key

La aplicación de consola original tenía la API Key **escrita directamente en el código** (`Program.cs`), lo cual es una mala práctica. En la versión web esto se corrigió:

```mermaid
flowchart TD
    subgraph Antes["❌ Antes (consola)"]
        A1["API Key hardcodeada<br/>en Program.cs"]
    end

    subgraph Ahora["✅ Ahora (Blazor)"]
        B1["appsettings.Development.json<br/>(local, en .gitignore)"]
        B2["Variables de entorno"]
        B3["User Secrets (dotnet)"]
        B1 & B2 & B3 --> B4["ChatOptions (IOptions)"]
        B4 --> B5["ChatService"]
    end
```

### Usar User Secrets (recomendado en desarrollo)

```powershell
cd ChatApp.Web
dotnet user-secrets init
dotnet user-secrets set "Chat:ApiKey" "TU_API_KEY_AQUI"
```

### Usar variables de entorno

```powershell
$env:Chat__ApiKey = "TU_API_KEY_AQUI"
dotnet run
```

> 🔐 Si una API Key fue commiteada por error, **revócala y genera una nueva** en la consola de Huawei Cloud.

---

## 🛠️ Solución de problemas

| Síntoma | Posible causa | Solución |
|---------|---------------|----------|
| `⚠️ Error al contactar el servicio (401)` | API Key inválida o ausente | Verifica `Chat:ApiKey`. |
| `⚠️ Error al contactar el servicio (404)` | Endpoint o modelo incorrecto | Revisa `Endpoint` y `Model`. |
| `⚠️ Ocurrió un error…` | Timeout o sin conexión | Comprueba red y firewall hacia Huawei. |
| El chat no hace scroll | `chat.js` no cargó | Verifica el `<script>` en `App.razor`. |
| Respuestas muy lentas | Latencia de la región | El timeout está en 120s; es normal según carga. |

Los *logs* de cada petición HTTP aparecen en la consola donde corre `dotnet run`:

```text
info: System.Net.Http.HttpClient.ChatService...
      Received HTTP response headers after ... - 200
```

---

## 🚀 Roadmap / Próximos pasos

- [ ] **Streaming** de respuestas (texto apareciendo en tiempo real con `stream: true`).
- [ ] Persistencia del historial (base de datos o almacenamiento local).
- [ ] Autenticación de usuarios y conversaciones por usuario.
- [ ] Soporte de **Markdown** en las respuestas del asistente.
- [ ] Parámetros configurables desde la UI (`temperature`, `max_tokens`).
- [x] **Contador de tokens** leyendo el campo `usage` de la respuesta (consumido por mensaje + acumulado de sesión).
- [ ] Persistir el acumulado de tokens entre recargas.
- [ ] Despliegue en la nube (Azure App Service / Container Apps).

---

## 📜 Licencia

Proyecto interno / educativo. Ajusta esta sección según corresponda.

---

> Generado para el proyecto **ConsoleApp10MToken_HuaweiCloud → ChatApp.Web**.
