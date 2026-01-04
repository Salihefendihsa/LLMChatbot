# LLM Chatbot - NTP Ödev 9

🤖 OpenAI uyumlu Chat Completions API kullanan, çok turlu sohbet destekli, streaming özellikli LLM Chatbot uygulaması.

## 📋 İçindekiler

- [Özellikler](#-özellikler)
- [Mimari](#-mimari)
- [Kurulum](#-kurulum)
- [Konfigürasyon](#-konfigürasyon)
- [Çalıştırma](#-çalıştırma)
- [API Kullanımı](#-api-kullanımı)
- [Console Client](#-console-client)
- [Testler](#-testler)
- [Proje Yapısı](#-proje-yapısı)

## 🚀 Özellikler

### Temel Özellikler
- ✅ **.NET 8** ile modern C# uygulaması
- ✅ **OpenAI uyumlu** Chat Completions API desteği
- ✅ **Çok turlu sohbet** (conversation memory)
- ✅ **Streaming cevap** (Server-Sent Events)
- ✅ **Rate limiting** (kullanıcı başına dakikada X istek)
- ✅ **Prompt injection koruması**
- ✅ **Tool/Function calling** (GetWeather, GetCurrentTime)
- ✅ **Swagger/OpenAPI** dokümantasyonu

### Teknik Özellikler
- 🏗️ **Clean Architecture** (Domain, Application, Infrastructure, Api)
- 💉 **Dependency Injection**
- 🔄 **HttpClientFactory** ile güvenli HTTP yönetimi
- 📝 **Structured logging**
- ⚠️ **Global error handling**
- 🧪 **xUnit testleri** (30+ test)
- 🔐 **UserSecrets** ile güvenli API key yönetimi

### Depolama Seçenekleri
- 💾 **InMemory** (varsayılan) - hızlı, geçici
- 🗃️ **SQLite** (opsiyonel) - kalıcı, EF Core ile

## 🏗️ Mimari

```
┌─────────────────────────────────────────────────────────────┐
│                     Presentation Layer                       │
│  ┌─────────────────┐  ┌──────────────────────────────────┐  │
│  │ Chatbot.Client  │  │          Chatbot.Api             │  │
│  │ (Console App)   │  │ (ASP.NET Core Web API)           │  │
│  └────────┬────────┘  └────────────────┬─────────────────┘  │
│           │                            │                     │
│           │         HTTP/SSE           │                     │
│           └────────────────────────────┘                     │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                     Application Layer                        │
│  ┌────────────────────────────────────────────────────┐     │
│  │              Chatbot.Application                    │     │
│  │  • IChatService   • IPromptBuilder                  │     │
│  │  • IRateLimiter   • IConversationStore             │     │
│  │  • IToolRouter    • IChatClient                    │     │
│  └────────────────────────────────────────────────────┘     │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    Infrastructure Layer                      │
│  ┌────────────────────────────────────────────────────┐     │
│  │            Chatbot.Infrastructure                   │     │
│  │  • OpenAICompatibleChatClient (HttpClient)         │     │
│  │  • InMemoryConversationStore                       │     │
│  │  • SqliteConversationStore (EF Core)               │     │
│  │  • SlidingWindowRateLimiter                        │     │
│  │  • ToolRouter (GetWeather, GetCurrentTime)         │     │
│  └────────────────────────────────────────────────────┘     │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                       Domain Layer                           │
│  ┌────────────────────────────────────────────────────┐     │
│  │               Chatbot.Domain                        │     │
│  │  • Entities: ChatMessage, ChatSession              │     │
│  │  • DTOs: Request/Response, OpenAI DTOs             │     │
│  │  • Configuration: Settings classes                │     │
│  │  • Exceptions: Custom exceptions                   │     │
│  └────────────────────────────────────────────────────┘     │
└─────────────────────────────────────────────────────────────┘
```

## 📦 Kurulum

### Gereksinimler
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- OpenAI API Key (veya uyumlu sağlayıcı)

### Adımlar

1. **Projeyi klonlayın veya indirin:**
```bash
git clone <repo-url>
cd LLMChatbot
```

2. **Bağımlılıkları yükleyin:**
```bash
dotnet restore
```

3. **API Key'i yapılandırın** (aşağıdaki Konfigürasyon bölümüne bakın)

4. **Uygulamayı derleyin:**
```bash
dotnet build
```

## ⚙️ Konfigürasyon

### 🔐 API Key (UserSecrets ile - ÖNERİLEN)

API key'inizi güvenli şekilde saklamak için UserSecrets kullanın:

```bash
# API projesinin dizinine gidin
cd src/Chatbot.Api

# UserSecrets'ı başlatın (eğer yoksa)
dotnet user-secrets init

# API key'i ekleyin
dotnet user-secrets set "OpenAI:ApiKey" "sk-your-api-key-here"
```

### Alternatif: Environment Variable

```bash
# Windows (PowerShell)
$env:OpenAI__ApiKey = "sk-your-api-key-here"

# Linux/macOS
export OpenAI__ApiKey="sk-your-api-key-here"
```

### appsettings.json Ayarları

```json
{
  "OpenAI": {
    "BaseUrl": "https://api.openai.com",
    "ApiKey": "",  // UserSecrets'tan gelecek
    "Model": "gpt-4o-mini",
    "Temperature": 0.7,
    "MaxTokens": 2048,
    "TimeoutSeconds": 120
  },
  
  "RateLimit": {
    "Enabled": true,
    "RequestsPerMinute": 20,
    "WindowSeconds": 60
  },
  
  "ConversationStore": {
    "Type": "InMemory",  // veya "Sqlite"
    "SqliteConnectionString": "Data Source=chatbot.db",
    "MaxMessagesPerSession": 100,
    "SessionTimeoutMinutes": 60
  }
}
```

### Farklı LLM Sağlayıcıları Kullanma

OpenAI dışında uyumlu sağlayıcılar için `BaseUrl` ve `Model` değerlerini değiştirin:

```json
// Azure OpenAI
{
  "OpenAI": {
    "BaseUrl": "https://YOUR-RESOURCE.openai.azure.com/openai/deployments/YOUR-DEPLOYMENT",
    "Model": "gpt-4"
  }
}

// Local LLM (Ollama, LM Studio vb.)
{
  "OpenAI": {
    "BaseUrl": "http://localhost:11434/v1",
    "Model": "llama2"
  }
}
```

## 🎮 Çalıştırma

### API Sunucusu

```bash
# Ana dizinden
dotnet run --project src/Chatbot.Api

# Veya API dizininden
cd src/Chatbot.Api
dotnet run
```

API varsayılan olarak `http://localhost:5000` adresinde çalışır.

### Console Client

```bash
# Önce API'nin çalıştığından emin olun, sonra:
dotnet run --project src/Chatbot.Client

# Farklı API adresi için:
dotnet run --project src/Chatbot.Client -- http://localhost:5000
```

### Her İkisini Birlikte (Farklı terminallerde)

**Terminal 1:**
```bash
dotnet run --project src/Chatbot.Api
```

**Terminal 2:**
```bash
dotnet run --project src/Chatbot.Client
```

## 📡 API Kullanımı

### Swagger UI
Tarayıcınızda açın: `http://localhost:5000/swagger`

### Endpoints

#### POST /api/chat/send - Mesaj Gönder (Non-streaming)

**Request:**
```json
{
  "sessionId": "00000000-0000-0000-0000-000000000000",  // Opsiyonel, boş bırakılırsa yeni oturum oluşur
  "message": "Merhaba, nasılsın?",
  "userId": "user123"  // Opsiyonel
}
```

**Response:**
```json
{
  "sessionId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "response": "Merhaba! Ben bir yapay zeka asistanıyım ve size yardımcı olmak için buradayım. Size nasıl yardımcı olabilirim?",
  "usage": {
    "promptTokens": 50,
    "completionTokens": 30,
    "totalTokens": 80
  },
  "elapsedMs": 1234,
  "toolCalled": false,
  "toolName": null
}
```

#### GET /api/chat/stream - Streaming (SSE)

**Request:**
```
GET /api/chat/stream?sessionId=a1b2c3d4-e5f6-7890-abcd-ef1234567890&message=Istanbul%20hava%20nasil
```

**Response (SSE):**
```
data: {"content":"İstanbul","isComplete":false}
data: {"content":"'da","isComplete":false}
data: {"content":" hava","isComplete":false}
data: {"content":" şu anda","isComplete":false}
...
data: {"content":"","isComplete":true}
data: [DONE]
```

#### POST /api/chat/reset - Oturum Sıfırla

**Request:**
```json
{
  "sessionId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Oturum geçmişi başarıyla temizlendi"
}
```

#### POST /api/chat/session - Yeni Oturum Oluştur

**Request:**
```
POST /api/chat/session?userId=user123
```

**Response:**
```json
{
  "sessionId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "message": "Oturum başarıyla oluşturuldu"
}
```

### cURL Örnekleri

```bash
# Yeni oturum oluştur
curl -X POST "http://localhost:5000/api/chat/session" -H "Content-Type: application/json"

# Mesaj gönder
curl -X POST "http://localhost:5000/api/chat/send" \
  -H "Content-Type: application/json" \
  -d '{"message": "Merhaba!"}'

# Session ile mesaj gönder
curl -X POST "http://localhost:5000/api/chat/send" \
  -H "Content-Type: application/json" \
  -d '{"sessionId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890", "message": "Istanbul hava nasıl?"}'

# Streaming
curl -N "http://localhost:5000/api/chat/stream?sessionId=a1b2c3d4-e5f6-7890-abcd-ef1234567890&message=Merhaba"

# Health check
curl "http://localhost:5000/health"
```

## 💻 Console Client

Console client, hem normal hem streaming modunu destekler.

### Komutlar

| Komut | Açıklama |
|-------|----------|
| `/help` | Yardım gösterir |
| `/stream` | Streaming moduna geçer |
| `/normal` | Normal moda geçer |
| `/reset` | Sohbet geçmişini temizler |
| `/new` | Yeni oturum başlatır |
| `/session` | Mevcut oturum ID'sini gösterir |
| `/exit` | Programdan çıkar |

### Örnek Kullanım

```
🤖 LLM CHATBOT İSTEMCİSİ - NTP ÖDEV 9 🤖

🔗 API URL: http://localhost:5000
📡 Mod: Streaming (SSE)

✅ API bağlantısı başarılı!

🆔 Oturum ID: a1b2c3d4-e5f6-7890-abcd-ef1234567890

📝 Sen: Merhaba!

🤖 Asistan: Merhaba! Size nasıl yardımcı olabilirim?

📝 Sen: İstanbul'da hava nasıl?

🤖 Asistan: İstanbul'da şu anda hava parçalı bulutlu ve sıcaklık 15°C civarında.
   ⏱️ 2341ms | 🔧 Tool: get_weather

📝 Sen: /reset
✅ Sohbet geçmişi temizlendi.

📝 Sen: /exit
Güle güle! 👋
```

## 🧪 Testler

### Testleri Çalıştırma

```bash
# Tüm testler
dotnet test

# Detaylı çıktı ile
dotnet test --logger "console;verbosity=detailed"

# Kod kapsama raporu ile
dotnet test --collect:"XPlat Code Coverage"
```

### Test Kategorileri

- **Domain Tests**: Entity ve DTO testleri
- **Application Tests**: PromptBuilder, servis testleri
- **Infrastructure Tests**: ConversationStore, RateLimiter, ToolRouter testleri

### Toplam: 30+ Unit Test

## 📁 Proje Yapısı

```
LLMChatbot/
├── 📄 LLMChatbot.sln
├── 📄 README.md
├── 📄 .gitignore
│
├── 📂 src/
│   ├── 📂 Chatbot.Domain/           # Entity'ler, DTO'lar, Configuration
│   │   ├── 📂 Entities/
│   │   │   ├── ChatMessage.cs
│   │   │   └── ChatSession.cs
│   │   ├── 📂 DTOs/
│   │   │   ├── ChatRequestDto.cs
│   │   │   ├── ChatResponseDto.cs
│   │   │   └── OpenAIDtos.cs
│   │   ├── 📂 Configuration/
│   │   │   └── OpenAISettings.cs
│   │   ├── 📂 Exceptions/
│   │   │   └── ChatbotException.cs
│   │   └── Chatbot.Domain.csproj
│   │
│   ├── 📂 Chatbot.Application/       # İş mantığı, arayüzler
│   │   ├── 📂 Interfaces/
│   │   │   ├── IChatService.cs
│   │   │   ├── IChatClient.cs
│   │   │   ├── IConversationStore.cs
│   │   │   ├── IRateLimiter.cs
│   │   │   ├── IToolRouter.cs
│   │   │   └── IPromptBuilder.cs
│   │   ├── 📂 Services/
│   │   │   ├── ChatService.cs
│   │   │   └── PromptBuilder.cs
│   │   └── Chatbot.Application.csproj
│   │
│   ├── 📂 Chatbot.Infrastructure/    # Altyapı implementasyonları
│   │   ├── 📂 ChatClients/
│   │   │   └── OpenAICompatibleChatClient.cs
│   │   ├── 📂 Stores/
│   │   │   ├── InMemoryConversationStore.cs
│   │   │   └── SqliteConversationStore.cs
│   │   ├── 📂 Data/
│   │   │   └── ChatbotDbContext.cs
│   │   ├── 📂 RateLimiting/
│   │   │   └── SlidingWindowRateLimiter.cs
│   │   ├── 📂 Tools/
│   │   │   └── ToolRouter.cs
│   │   ├── DependencyInjection.cs
│   │   └── Chatbot.Infrastructure.csproj
│   │
│   ├── 📂 Chatbot.Api/              # Web API
│   │   ├── 📂 Controllers/
│   │   │   └── ChatController.cs
│   │   ├── 📂 Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   └── Chatbot.Api.csproj
│   │
│   └── 📂 Chatbot.Client/           # Console istemci
│       ├── Program.cs
│       └── Chatbot.Client.csproj
│
└── 📂 tests/
    └── 📂 Chatbot.Tests/
        ├── 📂 Domain/
        │   └── ChatMessageTests.cs
        ├── 📂 Application/
        │   └── PromptBuilderTests.cs
        ├── 📂 Infrastructure/
        │   ├── InMemoryConversationStoreTests.cs
        │   ├── SlidingWindowRateLimiterTests.cs
        │   └── ToolRouterTests.cs
        └── Chatbot.Tests.csproj
```

## 🔧 Tool/Function Calling

Chatbot, model'in çağırabileceği iki örnek tool içerir:

### GetWeather
```json
{
  "name": "get_weather",
  "description": "Belirtilen şehir için güncel hava durumu bilgisini getirir",
  "parameters": {
    "city": "string (required)"
  }
}
```

Örnek soru: "İstanbul'da hava nasıl?"

### GetCurrentTime
```json
{
  "name": "get_current_time",
  "description": "Belirtilen saat dilimi için güncel saat bilgisini getirir",
  "parameters": {
    "timezone": "string (optional)"
  }
}
```

Örnek soru: "Şu an saat kaç?"

## 🛡️ Güvenlik

### Prompt Injection Koruması
- Tehlikeli pattern'ler tespit edilir ve engellenir
- Sistem mesajı asla açığa çıkarılmaz
- HTML/Script tag'leri temizlenir
- Maksimum mesaj uzunluğu kontrolü

### Rate Limiting
- Sliding window algoritması
- Kullanıcı başına dakikada 20 istek (yapılandırılabilir)
- 429 Too Many Requests yanıtı
- Retry-After header'ı

### API Key Güvenliği
- UserSecrets ile güvenli saklama
- Environment variable desteği
- Kod içinde hardcode YOK

## 📄 Lisans

Bu proje NTP (Network Programming) dersi ödev 9 için hazırlanmıştır.

---

**Hazırlayan:** NTP Ödev 9  
**Tarih:** 2026  
**.NET Version:** 8.0
