# Vision AI — Image Recognition App: Full Project Explanation

> **Purpose of this document:** A comprehensive walkthrough of every file, class, property, method, and data-flow decision in this project — written to help a recruiter or technical interviewer understand the full scope of the work.

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Technology Stack](#2-technology-stack)
3. [Architecture Overview](#3-architecture-overview)
4. [Project Structure](#4-project-structure)
5. [File-by-File Breakdown](#5-file-by-file-breakdown)
   - 5.1 [Program.cs](#51-programcs)
   - 5.2 [ImageRecognitionApp.csproj](#52-imagerecognitionappcsproj)
   - 5.3 [appsettings.json](#53-appsettingsjson)
   - 5.4 [Models/RecognitionResult.cs](#54-modelsrecognitionresultcs)
   - 5.5 [Services/ImageRecognitionService.cs](#55-servicesimagerecognitionservicecs)
   - 5.6 [Pages/Index.cshtml & Index.cshtml.cs](#56-pagesindexcshtml--indexcshtmlcs)
   - 5.7 [Pages/Shared/_Layout.cshtml](#57-pagesshared_layoutcshtml)
   - 5.8 [Pages/Error.cshtml & Error.cshtml.cs](#58-pageserrorcshtml--errorcshtmlcs)
   - 5.9 [wwwroot/ (Static Assets)](#59-wwwroot-static-assets)
6. [End-to-End Request/Response Flow](#6-end-to-end-requestresponse-flow)
7. [OpenAI API Integration Deep Dive](#7-openai-api-integration-deep-dive)
8. [Error Handling & Resilience Strategy](#8-error-handling--resilience-strategy)
9. [Security Considerations](#9-security-considerations)
10. [Configuration & Secrets Management](#10-configuration--secrets-management)
11. [Key Design Decisions](#11-key-design-decisions)
12. [How to Run](#12-how-to-run)

---

## 1. Project Overview

**Vision AI** is a full-stack web application built with **ASP.NET Core 10 Razor Pages** that lets a user upload any image and receive a structured AI-powered analysis in real time.

The primary user-facing AI interface is an **[Aicado AI](https://aicado.ai) hosted agent**, embedded as an iframe inside the Razor Page. Aicado AI provides a ready-made, chat-style multimodal widget that handles image uploads, calls its own AI backend, and streams results directly to the user — all without a server-side POST roundtrip. This means the app delivers a polished, production-quality AI experience with zero server-side AI code for the frontend interaction.

The project also includes a complete **server-side AI service** (`ImageRecognitionService`) built with the OpenAI .NET SDK, configured to call `gpt-4o-mini` via `aimlapi.com` (an OpenAI-compatible proxy). This service demonstrates how to integrate a multimodal LLM programmatically and returns a structured JSON payload:

| Field | Description |
|-------|-------------|
| `scene` | One-sentence summary of what the image shows |
| `objects` | List of detected objects, each with a confidence level |
| `colors` | Dominant colors in the image |
| `mood` | Emotional tone or atmosphere of the image |
| `details` | Rich 2–3 sentence description covering composition, lighting, and notable details |

Together the project demonstrates: embedding third-party AI widgets (Aicado), building a custom AI backend service (OpenAI SDK + aimlapi.com), proper dependency injection, service abstraction, resilient API calling with exponential back-off, and clean Razor Page architecture.

---

## 2. Technology Stack

| Layer | Technology | Version |
|-------|-----------|---------|
| Framework | ASP.NET Core Razor Pages | .NET 10 |
| **Primary AI (UI)** | **[Aicado AI](https://aicado.ai) — hosted multimodal chat agent** | Embedded iframe + JS SDK |
| Backend AI API | `gpt-4o-mini` via `aimlapi.com` (OpenAI-compatible proxy) | OpenAI NuGet 2.8.0 |
| NuGet Package | `OpenAI` | 2.8.0 |
| UI Styling | Bootstrap 5 + custom CSS (dark theme) | 5.x |
| JavaScript | Vanilla JS + jQuery (Bootstrap dependency) | — |
| Font | Inter (Google Fonts) | — |
| Configuration | `appsettings.json` + .NET User Secrets | — |
| Language | C# 13 | — |

---

## 3. Architecture Overview

The project uses a **dual-AI architecture** within a clean Razor Pages app:

```
┌──────────────────────────────────────────────────────────────┐
│                    Browser / Client                          │
└────────────────────┬─────────────────────────────────────────┘
                     │  GET /
┌────────────────────▼─────────────────────────────────────────┐
│          Presentation Layer (Razor Pages)                    │
│   Pages/Index.cshtml  ←→  Pages/Index.cshtml.cs (OnGet)      │
│   Renders page shell + embeds Aicado AI iframe               │
└────────┬──────────────────────────────────────────────────────┘
         │                            │
         │  (Primary AI path)         │  (Server-side AI capability)
         ▼                            ▼
┌─────────────────────┐   ┌───────────────────────────────────────┐
│   Aicado AI Iframe  │   │   Services/ImageRecognitionService.cs │
│  run.aicado.ai      │   │   IImageRecognitionService interface  │
│  Hosted multimodal  │   │   + OpenAI .NET SDK ChatClient        │
│  chat agent         │   └──────────────────┬────────────────────┘
│  (handles upload,   │                      │  HTTP (OpenAI-compatible)
│  AI call, display)  │   ┌──────────────────▼────────────────────┐
└─────────────────────┘   │  aimlapi.com → gpt-4o-mini (vision)  │
                          │  Returns structured JSON response     │
                          └───────────────────────────────────────┘
```

**Primary path:** The Aicado AI iframe is a fully hosted, no-code AI agent widget embedded directly into the Razor Page. It handles the entire user-facing flow (image upload → AI call → streaming response) client-side.

**Server-side path:** `ImageRecognitionService` is registered via **Dependency Injection** (`IImageRecognitionService` → `ImageRecognitionService`). The `PageModel` never instantiates it directly — it receives it through constructor injection — and it is ready to be wired to a POST handler.

---

## 4. Project Structure

```
ImageRecognitionApp/
│
├── Program.cs                      # App entry point, DI registration, middleware pipeline
├── ImageRecognitionApp.csproj      # Build target, NuGet references
├── appsettings.json                # App configuration (OpenAI keys, logging)
├── appsettings.Development.json    # Dev-only overrides
│
├── Models/
│   └── RecognitionResult.cs        # C# models that map to the AI JSON response
│
├── Services/
│   └── ImageRecognitionService.cs  # Interface + implementation for calling gpt-4o-mini via aimlapi.com
│
├── Pages/
│   ├── Index.cshtml                # Main page Razor template (UI)
│   ├── Index.cshtml.cs             # PageModel — handles GET / POST
│   ├── Error.cshtml                # Generic error display page
│   ├── Error.cshtml.cs             # Error PageModel
│   ├── Privacy.cshtml              # Privacy policy placeholder
│   ├── _ViewImports.cshtml         # Global using directives for all Razor pages
│   ├── _ViewStart.cshtml           # Default layout assignment
│   └── Shared/
│       ├── _Layout.cshtml          # Master page layout (nav, footer, scripts)
│       ├── _Layout.cshtml.css      # Scoped CSS for the layout
│       └── _ValidationScriptsPartial.cshtml  # jQuery validation scripts
│
├── wwwroot/
│   ├── css/site.css                # Global custom CSS (responsive font sizes, focus rings)
│   ├── js/site.js                  # Global custom JavaScript (currently minimal)
│   └── lib/                        # Client-side libraries (Bootstrap, jQuery, etc.)
│
└── Properties/
    └── launchSettings.json         # Local dev launch profiles (HTTPS ports, env vars)
```

---

## 5. File-by-File Breakdown

### 5.1 `Program.cs`

**Role:** Application entry point, service registration, and HTTP middleware pipeline configuration.

```csharp
using ImageRecognitionApp.Services;

var builder = WebApplication.CreateBuilder(args);
```
`WebApplication.CreateBuilder` sets up the host with default configuration sources (environment variables, `appsettings.json`, user secrets, command-line args) and the built-in DI container.

#### Upload Size Configuration

```csharp
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 20 * 1024 * 1024;  // 20 MB
});
builder.WebHost.ConfigureKestrel(k =>
    k.Limits.MaxRequestBodySize = 20 * 1024 * 1024);
```

There are **two independent limits** that must both be raised:
- `FormOptions.MultipartBodyLengthLimit` — governs the ASP.NET Core form-reading middleware (default 128 KB).
- `KestrelServerLimits.MaxRequestBodySize` — governs the underlying Kestrel web server (default 30 MB, but must match expectations). Both are set to **20 MB** so the user can upload large images without getting a 413 error.

#### Service Registration

```csharp
builder.Services.AddRazorPages();
builder.Services.AddScoped<IImageRecognitionService, ImageRecognitionService>();
```

- `AddRazorPages()` — registers the Razor Pages engine, Tag Helpers, and anti-forgery services.
- `AddScoped<IImageRecognitionService, ImageRecognitionService>()` — registers the AI service with **Scoped** lifetime, meaning one instance per HTTP request. This is appropriate because the service holds a `ChatClient` that is lightweight to construct and does not maintain state between calls.

#### Middleware Pipeline

```csharp
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
```

The pipeline executes **in order**:

| Middleware | Purpose |
|------------|---------|
| `UseExceptionHandler` | Catches unhandled exceptions in production and redirects to `/Error` |
| `UseHsts` | Adds `Strict-Transport-Security` header (HTTPS enforcement for browsers) |
| `UseHttpsRedirection` | Redirects all HTTP requests to HTTPS |
| `UseRouting` | Matches incoming URLs to endpoint handlers |
| `UseAuthorization` | Checks authorization policies (no policies configured here — placeholder for future auth) |
| `MapStaticAssets` | Serves files from `wwwroot/` with content hashing and compression |
| `MapRazorPages` | Registers all Razor Page routes |

---

### 5.2 `ImageRecognitionApp.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UserSecretsId>bf577255-ec33-40d6-a5ca-8134bb4fb923</UserSecretsId>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="OpenAI" Version="2.8.0" />
  </ItemGroup>
</Project>
```

| Property | Value | Explanation |
|----------|-------|-------------|
| `TargetFramework` | `net10.0` | Targets .NET 10 — the latest LTS release with performance improvements |
| `Nullable` | `enable` | Enables C# nullable reference types — forces explicit null handling, reducing `NullReferenceException` at runtime |
| `ImplicitUsings` | `enable` | Auto-imports common namespaces (`System`, `System.Collections.Generic`, etc.) so they don't clutter every file |
| `UserSecretsId` | GUID | Links this project to a local user-secrets store for secure API key storage during development |
| `OpenAI` (2.8.0) | NuGet package | The official OpenAI .NET client library providing `ChatClient`, `ChatMessage`, `ChatMessageContentPart`, etc. |

---

### 5.3 `appsettings.json`

```json
{
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*",
  "OpenAI": {
    "ApiKey": "YOUR_API_KEY_HERE",
    "BaseUrl": "https://api.aimlapi.com/v1",
    "Model": "gpt-4o-mini"
  }
}
```

| Key | Purpose |
|-----|---------|
| `Logging:LogLevel:Default` | Sets the minimum level for application logs to `Information` |
| `Logging:LogLevel:Microsoft.AspNetCore` | Suppresses verbose framework logs below `Warning` level |
| `AllowedHosts` | `"*"` allows requests from any host (suitable for dev; restrict in production) |
| `OpenAI:ApiKey` | The API key used to authenticate with the OpenAI (or compatible) API |
| `OpenAI:BaseUrl` | Optional: points to an alternative API endpoint (e.g., AI/ML API proxy or Azure OpenAI). If blank, the official `api.openai.com` is used |
| `OpenAI:Model` | Which model to invoke — `gpt-4o-mini` by default |

> **Security note:** `ApiKey` in `appsettings.json` is a placeholder only. In real usage `dotnet user-secrets` stores the real key outside source control.

---

### 5.4 `Models/RecognitionResult.cs`

This file defines the **data contract** between the AI service and the Razor Page UI. It contains two classes.

#### `RecognitionResult`

```csharp
public class RecognitionResult
{
    public string Scene { get; set; } = string.Empty;
    public List<DetectedObject> Objects { get; set; } = new();
    public List<string> Colors { get; set; } = new();
    public string Mood { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; }
    public string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
}
```

| Property | Type | Description |
|----------|------|-------------|
| `Scene` | `string` | One-sentence summary of the image scene (from AI) |
| `Objects` | `List<DetectedObject>` | All objects the AI detected in the image |
| `Colors` | `List<string>` | Dominant colors identified in the image (e.g., `"deep blue"`, `"golden yellow"`) |
| `Mood` | `string` | Emotional tone or atmosphere (e.g., `"serene"`, `"tense"`) |
| `Details` | `string` | Rich multi-sentence description of composition, lighting, and notable features |
| `AnalyzedAt` | `DateTime` | UTC timestamp injected by the service after a successful parse |
| `ErrorMessage` | `string?` | Nullable — populated only if the request or parsing failed |
| `HasError` *(computed)* | `bool` | Returns `true` when `ErrorMessage` is not null/whitespace. Used in the Razor view to branch between result display and error display |

#### `DetectedObject`

```csharp
public class DetectedObject
{
    public string Name { get; set; } = string.Empty;
    public string Confidence { get; set; } = "medium";

    public string ConfidenceBadgeClass => Confidence.ToLowerInvariant() switch
    {
        "high"   => "badge-high",
        "low"    => "badge-low",
        _        => "badge-medium"
    };
}
```

| Property | Type | Description |
|----------|------|-------------|
| `Name` | `string` | Human-readable object label (e.g., `"car"`, `"tree"`) |
| `Confidence` | `string` | AI-assigned confidence level: `"high"`, `"medium"`, or `"low"` |
| `ConfidenceBadgeClass` *(computed)* | `string` | Maps confidence to a CSS class name using a C# **switch expression**. Drives color-coded badge rendering in the UI without any conditional logic in the Razor template |

> **Design highlight:** `ConfidenceBadgeClass` is a computed property on the model — it keeps display logic out of both the Razor view and the service, centralizing it in the model where it semantically belongs.

---

### 5.5 `Services/ImageRecognitionService.cs`

The most technically complex file. It defines the interface and the full implementation for calling the OpenAI API.

#### Interface

```csharp
public interface IImageRecognitionService
{
    Task<RecognitionResult> AnalyzeImageAsync(Stream imageStream, string contentType, string fileName);
}
```

The interface abstracts the AI provider. Future improvements could swap OpenAI for Azure OpenAI or Google Gemini without touching any other file.

**Parameters:**
- `imageStream` — raw binary stream of the uploaded image
- `contentType` — MIME type (e.g., `image/jpeg`) needed by the OpenAI API to correctly decode the image
- `fileName` — used only for logging; not sent to the AI

#### Constructor & Dependency Injection

```csharp
public ImageRecognitionService(IConfiguration configuration, ILogger<ImageRecognitionService> logger)
{
    _logger = logger;
    var apiKey = configuration["OpenAI:ApiKey"];
    // Guard clause — fail fast if key is missing
    if (string.IsNullOrWhiteSpace(apiKey))
        throw new InvalidOperationException("OpenAI:ApiKey is not configured...");

    var baseUrl = configuration["OpenAI:BaseUrl"];
    var credential = new ApiKeyCredential(apiKey);
    var options = string.IsNullOrWhiteSpace(baseUrl)
        ? null
        : new OpenAIClientOptions { Endpoint = new Uri(baseUrl) };

    var model = configuration["OpenAI:Model"] ?? "gpt-4o-mini";
    var client = options is null ? new OpenAIClient(credential) : new OpenAIClient(credential, options);
    _chatClient = client.GetChatClient(model);
}
```

The constructor:
1. Reads `OpenAI:ApiKey` from configuration and throws **immediately** (`fail-fast`) if it is absent — giving a clear startup error rather than a cryptic runtime failure.
2. Optionally reads `BaseUrl` — if provided, it creates an `OpenAIClientOptions` with a custom endpoint (enables use of compatible APIs like Azure OpenAI or proxy providers).
3. Falls back to `gpt-4o-mini` if no model is configured.

#### System Prompt

```csharp
private const string SystemPrompt =
    "You are an expert image analysis AI. Analyze the provided image and return ONLY a valid JSON object " +
    "(no markdown, no code fences, no extra text) with exactly this structure:\n" +
    "{ \"scene\": \"...\", \"objects\": [...], \"colors\": [...], \"mood\": \"...\", \"details\": \"...\" }\n" +
    "List up to 15 objects. Be concise but accurate.";
```

The system prompt is a **critical prompt-engineering artifact**. It instructs the model to:
- Return **only** raw JSON (no surrounding markdown fences) for deterministic parsing.
- Follow a **strict schema** that exactly matches `RecognitionResult`.
- Limit objects to 15 — preventing unbounded response sizes.

#### `AnalyzeImageAsync` — Core Method

```csharp
public async Task<RecognitionResult> AnalyzeImageAsync(Stream imageStream, string contentType, string fileName)
```

**Step 1 — Buffer the stream:**
```csharp
using var ms = new MemoryStream();
await imageStream.CopyToAsync(ms);
var imageBytes = ms.ToArray();
var imageData = BinaryData.FromBytes(imageBytes);
```
The `Stream` from the uploaded file cannot be shared or re-read, so it is first copied into a `MemoryStream`. `BinaryData` is the type the OpenAI SDK requires for raw binary payloads.

**Step 2 — Construct the multimodal message:**
```csharp
var messages = new List<ChatMessage>
{
    new SystemChatMessage(SystemPrompt),
    new UserChatMessage(
        ChatMessageContentPart.CreateTextPart("Please analyze this image..."),
        ChatMessageContentPart.CreateImagePart(imageData, contentType)
    )
};
```
A `UserChatMessage` contains **two content parts** — a text instruction and the binary image data. This is the multimodal capability of GPT-4o mini. The `contentType` tells the API how to decode the bytes (e.g., `image/png`).

**Step 3 — Retry loop with exponential back-off:**
```csharp
const int maxAttempts = 4;
int delayMs = 15000; // Start at 15 seconds
for (int attempt = 1; attempt <= maxAttempts; attempt++)
{
    try
    {
        var completion = await _chatClient.CompleteChatAsync(messages);
        var rawJson = completion.Value.Content[0].Text?.Trim() ?? string.Empty;
        _logger.LogInformation("Response for {File} (attempt {Attempt}): {Json}", fileName, attempt, rawJson);
        return ParseResponse(rawJson);
    }
    catch (ClientResultException ex) when ((int)ex.Status == 429 && attempt < maxAttempts)
    {
        _logger.LogWarning("Rate limited (429)... Retrying in {Delay}ms", delayMs);
        await Task.Delay(delayMs);
        delayMs *= 2; // 15s → 30s → 60s
    }
}
```

- **HTTP 429** (Too Many Requests) is a standard rate-limit response. Rather than failing immediately, the app retries up to 4 times.
- Delays follow **exponential back-off**: 15s → 30s → 60s. This pattern is a standard resilience technique that reduces load on a rate-limited API while giving it time to reset.
- The `when` clause on the `catch` is a **C# exception filter** — it only catches 429 errors, allowing other status codes (401, 500, etc.) to propagate normally.
- `_logger.LogInformation` logs the raw JSON for every successful call — invaluable during development/debugging.

#### `ParseResponse` — JSON Deserialization

```csharp
private static RecognitionResult ParseResponse(string json)
{
    var cleaned = json
        .TrimStart('`', '\n', '\r', ' ')
        .TrimEnd('`', '\n', '\r', ' ');

    if (cleaned.StartsWith("json", StringComparison.OrdinalIgnoreCase))
        cleaned = cleaned[4..].TrimStart();

    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    var result = JsonSerializer.Deserialize<RecognitionResult>(cleaned, options);
    if (result is null)
        return new RecognitionResult { ErrorMessage = "Could not parse AI response." };

    result.AnalyzedAt = DateTime.UtcNow;
    return result;
}
```

| Step | Why |
|------|-----|
| Strip markdown fences (`` ` ``) | Models sometimes wrap JSON in ` ```json ` blocks despite instructions not to — this is a defensive sanitization step |
| Strip leading `json` keyword | Handles the case where only the keyword without fences is returned |
| `PropertyNameCaseInsensitive = true` | JSON keys from the AI (`"scene"`) are lowercase; C# properties (`Scene`) are PascalCase — this option bridges the gap without requiring custom converters |
| Null check after `Deserialize` | `JsonSerializer.Deserialize` can return `null` if the input is a JSON `null` literal |
| `AnalyzedAt = DateTime.UtcNow` | Stamps the result with the server-side UTC time of successful parsing |

---

### 5.6 `Pages/Index.cshtml` & `Index.cshtml.cs`

#### `Index.cshtml.cs` — PageModel

```csharp
public class IndexModel : PageModel
{
    public void OnGet() { }
}
```

The `IndexModel` is intentionally minimal. The current version of the page embeds the AI analyzer as an **iframe** pointing to an Aicado AI hosted agent — so no server-side POST handler is needed in the page model. The `OnGet()` method is a no-op placeholder that enables the route to respond to GET requests and render the view.

> This is a valid architectural choice: the heavy lifting (image upload → AI call → response rendering) is handled by the embedded Aicado iframe, offloading it entirely to an external hosted UI.

#### `Index.cshtml` — Razor Template

The page renders:

1. **Hero section** — title and subtitle with a gradient text effect using CSS `linear-gradient` on `-webkit-background-clip: text`.
2. **Aicado AI iframe** — an embedded chat widget from `run.aicado.ai` that handles multimodal image input natively.
3. **Attribution footer** — links back to `aicado.ai`.

```cshtml
<iframe src="https://run.aicado.ai/llm/1772037876446x634380333452886000"
        width="100%" height="680"
        frameborder="0" scrolling="no"
        allow="clipboard-read; clipboard-write; microphone; camera">
</iframe>
```

The `allow` attribute grants the iframe **clipboard and camera access** so users can paste images directly from their clipboard or capture from a camera.

The `@section Scripts` block loads the Aicado JS SDK:
```cshtml
@section Scripts {
    <script src="https://cdn.jsdelivr.net/gh/aicado-ai/aicado/aicado.js"></script>
}
```

---

### 5.7 `Pages/Shared/_Layout.cshtml`

The master layout applied to all pages. Key aspects:

| Element | Detail |
|---------|--------|
| **Dark theme** | `background:#0f1117; color:#e2e8f0` — a near-black background with light text, consistent with modern AI tools |
| **Navigation bar** | Dark gradient navbar showing the brand `Vision AI` and a "Powered by GPT-4o mini" label |
| **Google Fonts** | Inter font loaded via `preconnect` and `@import` for a clean, modern sans-serif that matches the AI/tech aesthetic |
| **Bootstrap 5** | Responsive grid and component library loaded from `wwwroot/lib/` (bundled locally, not CDN, for offline reliability) |
| **`@RenderBody()`** | Injects each page's unique content into the middle of the layout |
| **`@RenderSectionAsync("Scripts")`** | Optional section — allows individual pages to inject page-specific scripts at the bottom of `<body>` (after jQuery and Bootstrap are loaded) |

---

### 5.8 `Pages/Error.cshtml` & `Error.cshtml.cs`

```csharp
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public void OnGet()
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
    }
}
```

| Attribute / Property | Purpose |
|---------------------|---------|
| `[ResponseCache(NoStore = true)]` | Prevents the browser or proxy from caching error pages — ensures users always see a fresh error page |
| `[IgnoreAntiforgeryToken]` | Error pages can be reached via redirects that don't carry CSRF tokens |
| `RequestId` | Captures the ASP.NET Core trace ID (or `Activity.Current.Id` for distributed tracing) so errors can be correlated in logs |
| `ShowRequestId` | Computed property — `true` only when a request ID exists; avoids rendering an empty label in the UI |

---

### 5.9 `wwwroot/` (Static Assets)

| File/Folder | Role |
|-------------|------|
| `css/site.css` | Global custom stylesheet. Sets responsive font sizes (`14px` on mobile → `16px` on ≥768px), focus ring styles for accessibility, and body bottom margin |
| `js/site.js` | Placeholder for custom JavaScript. Currently empty — page interactivity is handled by the embedded Aicado iframe |
| `lib/bootstrap/` | Bootstrap 5 CSS and JS bundle (locally hosted) |
| `lib/jquery/` | jQuery — required by Bootstrap's JavaScript components and validation scripts |
| `lib/jquery-validation/` | Client-side form validation library |
| `lib/jquery-validation-unobtrusive/` | ASP.NET's unobtrusive validation adapter that wires HTML `data-val-*` attributes to jQuery Validation |

---

## 6. End-to-End Request/Response Flow

### Primary Flow — Aicado AI Iframe (live, user-facing)

```
User opens browser
        │
        ▼
GET /  ──────────────────────────────────────►  IndexModel.OnGet()  (returns 200 OK)
                                                         │
                                                         ▼
                                               Razor renders Index.cshtml
                                               ASP.NET injects layout + iframe HTML
                                                         │
                                                         ▼
                          Browser loads Aicado JS SDK from CDN
                          Aicado iframe initialises at run.aicado.ai/llm/...
                                                         │
User pastes or uploads an image into the Aicado chat widget
        │
        ▼
Aicado JS SDK sends image → Aicado AI cloud endpoint
        │
        ▼
Aicado AI processes image using its own model pipeline
        │
        ▼
Streamed response rendered directly inside the iframe
(scene description, detected objects, colors, mood, details)
        │
        ▼
User reads the structured analysis — no page reload required
```

### Server-Side Flow — `ImageRecognitionService` (backend AI capability)

This flow activates when a POST handler in `IndexModel` calls `IImageRecognitionService.AnalyzeImageAsync`:

```
POST /  (multipart/form-data with image file)
        │
        ▼
IndexModel.OnPostAsync(IFormFile image)
        │  Reads image.OpenReadStream(), image.ContentType, image.FileName
        ▼
IImageRecognitionService.AnalyzeImageAsync(stream, contentType, fileName)
        │
        ├─► Buffer stream into MemoryStream → byte[]
        ├─► Build ChatMessage list [SystemChatMessage + UserChatMessage with image bytes]
        ├─► await _chatClient.CompleteChatAsync(messages)
        │       │
        │       ▼
        │   aimlapi.com  →  gpt-4o-mini (vision model)
        │   Returns raw JSON: { "scene": "...", "objects": [...], ... }
        │       │
        ├─◄─────┘
        ├─► ParseResponse(rawJson) → RecognitionResult object
        │       ├─ Strip markdown fences (defensive sanitization)
        │       ├─ JsonSerializer.Deserialize<RecognitionResult>
        │       └─ Set AnalyzedAt = DateTime.UtcNow
        ▼
IndexModel receives RecognitionResult
        │
        ▼
Razor view binds RecognitionResult properties → renders HTML
        │
        ▼
Browser displays: scene, objects with confidence badges, colors, mood, details
```

---

## 7. AI Integration Deep Dive

### 7a. Aicado AI — Frontend Agent (Primary)

[Aicado AI](https://aicado.ai) is a no-code/low-code AI agent platform that lets you publish a configured multimodal AI agent at a hosted URL. The app integrates it via:

| Integration Point | Detail |
|------------------|--------|
| **Iframe embed** | `<iframe src="https://run.aicado.ai/llm/{agentId}">` — loads a fully self-contained chat UI |
| **JS SDK** | `aicado.js` loaded from jsDelivr CDN — handles agent initialisation, message passing, and streaming |
| **`allow` attribute** | `clipboard-read; clipboard-write; microphone; camera` — grants the iframe permissions for clipboard paste and camera capture |
| **No server code** | All AI calls originate from the browser to Aicado's endpoints; the ASP.NET server serves only the HTML shell |

This is an example of the **Backend-for-Frontend (BFF) inversion** pattern — where the AI complexity is delegated to a specialised external service rather than implemented inline.

---

### 7b. OpenAI-Compatible API via aimlapi.com — Server-Side Service

The `appsettings.json` configures `OpenAI:BaseUrl` as `https://api.aimlapi.com/v1`. **AI/ML API** (`aimlapi.com`) is an OpenAI-compatible API gateway that aggregates hundreds of models. Because the `OpenAI` .NET SDK supports a custom `Endpoint` via `OpenAIClientOptions`, pointing it at aimlapi.com requires zero code changes — only a configuration swap.

### SDK Classes Used

| Class | Package | Purpose |
|-------|---------|---------|
| `OpenAIClient` | `OpenAI` | Root client — authenticates and creates sub-clients |
| `ChatClient` | `OpenAI.Chat` | Handles the Chat Completions endpoint specifically |
| `SystemChatMessage` | `OpenAI.Chat` | Sets the AI's role and behavioral constraints via system prompt |
| `UserChatMessage` | `OpenAI.Chat` | Carries the human-side of the conversation |
| `ChatMessageContentPart` | `OpenAI.Chat` | Represents one part of a multipart message (text or image) |
| `ApiKeyCredential` | `System.ClientModel` | Wraps the API key in a secure credential object |
| `OpenAIClientOptions` | `OpenAI` | Allows overriding the base URL for custom endpoints |
| `BinaryData` | `System` | .NET type representing raw binary data — required by `CreateImagePart` |
| `ClientResultException` | `System.ClientModel` | Exception thrown for non-2xx API responses; exposes `.Status` (HTTP status code) |

### Multimodal Message Construction

`gpt-4o-mini` is a **vision model** — it accepts both text and images in the same message. The `UserChatMessage` constructor accepts an array of `ChatMessageContentPart` objects:
- `CreateTextPart(string)` — sends a text instruction
- `CreateImagePart(BinaryData, string mimeType)` — sends raw image bytes **inline** (base64-encoded internally by the SDK, avoiding a separate file upload step)

### JSON Parsing Strategy

`System.Text.Json` is used (not Newtonsoft.Json) — it is built into .NET and faster. `PropertyNameCaseInsensitive = true` handles the case mismatch between the AI's snake_case/camelCase JSON and C#'s PascalCase properties automatically.

---

## 8. Error Handling & Resilience Strategy

The app handles failures at multiple layers:

| Layer | Failure Scenario | Handling |
|-------|-----------------|----------|
| **Startup** | Missing `OpenAI:ApiKey` | `InvalidOperationException` thrown in constructor — crash-fast with a clear message |
| **API Call** | HTTP 429 Rate Limit | Retry up to 4 times with 15s → 30s → 60s exponential back-off |
| **API Call** | 429 exhausted after all retries | Returns `RecognitionResult { ErrorMessage = "Rate limit reached..." }` — user sees a friendly message, not a crash |
| **API Call** | Any other exception (401, 500, network) | Caught by outer `catch (Exception ex)` — logs the error, returns `RecognitionResult { ErrorMessage = ex.Message }` |
| **JSON Parsing** | Model returns malformed JSON | `JsonException` caught in `ParseResponse` — returns result with `ErrorMessage` and raw response in `Details` for debugging |
| **JSON Parsing** | Model wraps JSON in markdown fences | Sanitization step strips fences before deserialization |
| **HTTP Pipeline** | Any unhandled exception | `app.UseExceptionHandler("/Error")` redirects to the Error page in production |

---

## 9. Security Considerations

| Concern | Implementation |
|---------|---------------|
| **API Key Security** | Key is stored in .NET User Secrets (dev) or environment variables (production) — never hardcoded in source |
| **HTTPS Enforcement** | `UseHttpsRedirection` + `UseHsts` ensure all traffic is encrypted |
| **Upload Size Limit** | 20 MB cap prevents resource exhaustion and denial-of-service via oversized payloads |
| **Anti-Forgery** | Razor Pages automatically validates CSRF tokens on POST requests |
| **Input Validation** | `contentType` is passed directly to the OpenAI SDK (not used as HTML), mitigating injection risk |
| **Nullable Reference Types** | Enabled project-wide — eliminates an entire class of null-dereference bugs at compile time |

---

## 10. Configuration & Secrets Management

The app uses the **ASP.NET Core configuration system** which reads from multiple sources in priority order (last source wins):

```
1. appsettings.json          (committed to source — no secrets here)
2. appsettings.{env}.json    (e.g., appsettings.Development.json)
3. User Secrets              (development machine only — stored outside the project)
4. Environment Variables     (production deployment)
5. Command-line arguments
```

**To set the API key via User Secrets (recommended for dev):**
```bash
cd ImageRecognitionApp
dotnet user-secrets set "OpenAI:ApiKey" "sk-your-real-key-here"
```

**To set via environment variable (recommended for production):**
```bash
# Linux/macOS
export OpenAI__ApiKey="sk-your-real-key-here"

# Windows PowerShell
$env:OpenAI__ApiKey = "sk-your-real-key-here"
```
Note: double underscores (`__`) represent the `:` separator in environment variable names.

**To use an alternative API endpoint (e.g., `aimlapi.com`):**
```json
"OpenAI": {
  "BaseUrl": "https://api.aimlapi.com/v1",
  "Model": "gpt-4o-mini"
}
```

---

## 11. Key Design Decisions

### 1. Aicado AI Iframe as the Primary Frontend
Instead of building a custom file-upload form, result-rendering template, and streaming handler from scratch, the app embeds an Aicado AI hosted agent via `<iframe>`. This delivers:
- A polished, production-quality multimodal chat UI in a few lines of HTML
- Streaming AI responses with no WebSocket or SSE plumbing required on the server
- Reduced attack surface — no file bytes ever touch the ASP.NET server for the frontend flow
- Faster iteration — the agent's behavior can be updated on Aicado's dashboard without redeploying the .NET app

### 2. Interface Abstraction for the Server-Side AI Service
`IImageRecognitionService` decouples the Razor Page from the OpenAI SDK. This enables:
- Unit testing of `IndexModel` with a mock service
- Swapping `aimlapi.com` for Azure OpenAI, direct OpenAI, Google Gemini, or a local Ollama model without touching `Program.cs` or any page — only `appsettings.json` changes

### 3. Scoped Service Lifetime
`AddScoped` gives one `ImageRecognitionService` instance per HTTP request. The `ChatClient` is cheap to construct (no connection pool) and stateless, making Scoped the right choice. `Singleton` would be equally valid here but Scoped is safer when configuration could theoretically change per-tenant.

### 4. Structured JSON Prompting
Requiring the model to return **only valid JSON** (enforced by the system prompt) makes parsing deterministic and removes the need for regex or NLP post-processing. The `ParseResponse` sanitization handles the small edge case of models still adding fences.

### 5. Computed Properties on Models
`RecognitionResult.HasError` and `DetectedObject.ConfidenceBadgeClass` are computed properties. This approach:
- Keeps Razor templates clean (`@if (Model.Result.HasError)` instead of `@if (!string.IsNullOrWhiteSpace(Model.Result.ErrorMessage))`)
- Centralizes display logic in the model layer
- Makes the model self-documenting

### 6. Exponential Back-off for Rate Limits
Rather than failing on a 429, the app retries with increasing delays. This is especially important for free-tier API keys with strict per-minute quotas. The delay sequence (15s → 30s → 60s) is calibrated to typical Gemini/OpenAI free-tier reset windows.

### 7. Fail-Fast on Missing Configuration
Throwing `InvalidOperationException` in the constructor — rather than at call time — means a misconfigured app fails loudly at startup rather than serving broken requests for every user. This is a standard "fail fast" principle.

---

## 12. How to Run

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- An [Aicado AI](https://aicado.ai) account with a configured agent (the iframe `src` URL is already embedded in `Index.cshtml`)
- An API key for [aimlapi.com](https://aimlapi.com) (or any OpenAI-compatible API) for the server-side `ImageRecognitionService`

### Steps

```bash
# 1. Clone and navigate
cd ImageRecognitionApp

# 2. Set your API key securely
dotnet user-secrets set "OpenAI:ApiKey" "sk-your-key-here"

# 3. (Optional) Override the model or base URL
dotnet user-secrets set "OpenAI:BaseUrl" "https://api.aimlapi.com/v1"
dotnet user-secrets set "OpenAI:Model" "gpt-4o-mini"

# 4. Run
dotnet run

# 5. Open in browser
# https://localhost:5001  (or URL shown in terminal)
```

### Building for Production

```bash
dotnet publish -c Release -o ./publish
```

The output in `./publish` can be deployed to any host supporting .NET 10: Azure App Service, AWS Elastic Beanstalk, Docker, or a bare Linux/Windows server.

---

*Document generated: February 2026 | Project: Vision AI — ASP.NET Core 10 Image Recognition*
