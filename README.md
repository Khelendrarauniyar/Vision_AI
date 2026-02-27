# Vision AI — Image Recognition App

An ASP.NET Core Razor Pages web application that uses **OpenAI GPT-4o mini** to analyze images and identify objects, scenes, colors, and mood.

## Features
- **Drag-and-drop** image upload (or click to browse)
- Supports JPEG, PNG, WebP, GIF, BMP, TIFF (up to 20 MB)
- Live image preview before analysis  
- AI-powered detection of objects with confidence levels (high / medium / low)
- Dominant color extraction
- Scene summary, mood/atmosphere, and rich description
- Modern dark-themed UI

## Getting Started

### 1. Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- An [OpenAI API key](https://platform.openai.com/api-keys) with access to `gpt-4o-mini`

### 2. Configure your API Key

**Option A — User Secrets (recommended, keeps key out of source control):**
```bash
cd ImageRecognitionApp
dotnet user-secrets set "OpenAI:ApiKey" "sk-your-key-here"
```

**Option B — appsettings.json (dev only, do NOT commit):**
Edit `appsettings.json` and replace `YOUR_OPENAI_API_KEY_HERE` with your real key.

### 3. Run
```bash
dotnet run
```
Then open https://localhost:5001 (or the URL shown in your terminal).

## Project Structure
```
ImageRecognitionApp/
├── Models/
│   └── RecognitionResult.cs       # Data models for AI response
├── Services/
│   └── ImageRecognitionService.cs # OpenAI GPT-4o mini integration
├── Pages/
│   ├── Index.cshtml               # Main UI (drag-drop + results)
│   └── Index.cshtml.cs            # Page model / form handler
├── Program.cs                     # DI registration, upload limits
└── appsettings.json               # Configuration (add your API key here)
```

## How It Works
1. User uploads an image via the drag-and-drop zone
2. The server reads the image bytes and base64-encodes them  
3. `ImageRecognitionService` sends the image to GPT-4o mini with a structured JSON prompt
4. The model returns a JSON payload containing scene, detected objects, colors, mood, and description
5. The Razor Page deserializes and renders the results with color-coded confidence badges
