using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PharmaNova.Data;
using PharmaNova.ViewModels;

namespace PharmaNova.Services
{
    public class AiAssistantService : IAiAssistantService
    {
        private const string WorkingModelCacheKey = "Gemini:WorkingModel";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly ApplicationDbContext _db;
        private readonly ISettingService _settings;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AiAssistantService> _logger;

        public AiAssistantService(
            ApplicationDbContext db,
            ISettingService settings,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            ILogger<AiAssistantService> logger)
        {
            _db = db;
            _settings = settings;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _logger = logger;
        }

        public bool IsConfigured() => !string.IsNullOrWhiteSpace(GetApiKey());

        public async Task<AiChatResponse> AskAsync(
            string userMessage,
            IReadOnlyList<AiChatTurn>? history,
            string currentUserName,
            string currentUsernameKey,
            string currentRole,
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
                return new AiChatResponse { Success = false, Error = "Please enter a question or prompt." };

            var apiKey = GetApiKey();
            if (string.IsNullOrWhiteSpace(apiKey))
                return new AiChatResponse { Success = false, Error = "Gemini API key is not configured in User Secrets." };

            try
            {
                var liveContext = await BuildLivePharmacyContextAsync(
                    currentUserName,
                    currentUsernameKey,
                    currentRole,
                    isAdmin,
                    cancellationToken);

                var accessRule = isAdmin
                    ? "The current user is an ADMINISTRATOR with full access to store-wide sales, revenue, valuation, and inventory metrics."
                    : "STRICT PRIVACY RULE: The current user is a COUNTER CASHIER (non-admin). You MUST NOT reveal store-wide total sales, total daily/weekly revenue, other staff sales, or inventory cost/valuation figures. If asked about overall shop sales or profit reports, politely state that store-wide financial and sales reports are restricted to Administrators, and offer to share only their own personal counter sales count/total or help with medicine stock, expiry, prices, and generic substitutes.";

                var systemPrompt =
                    "You are PharmaNova AI Copilot, an intelligent pharmacy operations and clinical reference assistant " +
                    "embedded inside the PharmaNova Pharmacy Management System.\n" +
                    "Rules:\n" +
                    "1. " + accessRule + "\n" +
                    "2. For store stock, expiry, sales, and exact shop prices, strictly use the LIVE PHARMACY SNAPSHOT below. " +
                    "If a medicine is NOT found in the snapshot, first clearly state that it is not currently in the store's inventory, " +
                    "and then provide its general Bangladesh market reference (generic name, manufacturer, and approximate MRP) with a brief note to verify the latest price.\n" +
                    "3. When asked for substitute medicines, match items sharing the same Generic name that currently have ValidStock > 0.\n" +
                    "4. Respond in the same language the user asks in (English, Bengali, or Banglish), keeping medicine names, batch numbers, and currency symbols exact.\n" +
                    "5. Keep responses concise, structured with clear bullet points, and actionable.\n" +
                    "6. If a question involves clinical dosage or patient medical advice, include a brief reminder to verify with a licensed physician or pharmacist.\n\n" +
                    liveContext;

                var contents = new List<GeminiContent>();

                if (history != null && history.Count > 0)
                {
                    foreach (var turn in history.TakeLast(8))
                    {
                        if (string.IsNullOrWhiteSpace(turn.Text)) continue;
                        var role = string.Equals(turn.Role, "model", StringComparison.OrdinalIgnoreCase) ? "model" : "user";
                        contents.Add(new GeminiContent
                        {
                            Role = role,
                            Parts = new List<GeminiPart> { new() { Text = turn.Text.Trim() } }
                        });
                    }
                }

                contents.Add(new GeminiContent
                {
                    Role = "user",
                    Parts = new List<GeminiPart> { new() { Text = userMessage.Trim() } }
                });

                var payload = new GeminiRequest
                {
                    SystemInstruction = new GeminiContent
                    {
                        Parts = new List<GeminiPart> { new() { Text = systemPrompt } }
                    },
                    Contents = contents,
                    GenerationConfig = new GeminiGenerationConfig
                    {
                        Temperature = 0.3,
                        MaxOutputTokens = 1024
                    }
                };

                var (ok, replyText, error) = await SendGeminiRequestAsync(apiKey, payload, cancellationToken);
                if (!ok)
                    return new AiChatResponse { Success = false, Error = error };

                return new AiChatResponse
                {
                    Success = true,
                    Reply = replyText!.Trim(),
                    Timestamp = DateTime.Now.ToString("hh:mm tt")
                };
            }
            catch (TaskCanceledException)
            {
                return new AiChatResponse { Success = false, Error = "The AI request timed out. Please try again." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while querying Gemini AI Assistant.");
                return new AiChatResponse { Success = false, Error = "An unexpected error occurred while contacting the AI assistant." };
            }
        }

        public async Task<MedicineAutoFillResult> SuggestMedicineDetailsAsync(
            string medicineName,
            string? strength,
            IReadOnlyList<string> categories,
            IReadOnlyList<string> types,
            IReadOnlyList<string> units,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(medicineName))
                return new MedicineAutoFillResult { Success = false, Error = "Please enter a medicine name first." };

            var apiKey = GetApiKey();
            if (string.IsNullOrWhiteSpace(apiKey))
                return new MedicineAutoFillResult { Success = false, Error = "Gemini API key is not configured." };

            try
            {
                var catList = categories.Count > 0 ? string.Join(", ", categories) : "Pain Relief, Antibiotic, Antacid, Cold and Flu, Vitamin and Supplement, Skin Care, Baby Care, Medical Device";
                var typeList = types.Count > 0 ? string.Join(", ", types) : "Tablet, Capsule, Syrup, Suspension, Injection, Cream, Ointment, Drops, Inhaler, Powder";
                var unitList = units.Count > 0 ? string.Join(", ", units) : "Piece, Strip, Bottle, Box, Tube, Vial, Sachet, Pack";

                var systemPrompt =
                    "You are a pharmaceutical catalog specialist for Bangladesh retail pharmacies (DGDA commercial brands like Square, Beximco, Incepta, Renata, Healthcare, Opsonin, Acme, Aristopharma, Eskayef).\n" +
                    "Given a medicine brand name and optional strength, return ONLY a valid JSON object (no markdown fences, no commentary) with exact keys:\n" +
                    "{\n" +
                    "  \"strength\": \"string (e.g. 500 mg, 10 mg, 60 ml; infer standard strength if omitted)\",\n" +
                    "  \"genericName\": \"string (active ingredient / INN name, e.g. Montelukast, Paracetamol, Omeprazole)\",\n" +
                    "  \"manufacturerName\": \"string (Bangladeshi manufacturer if known, e.g. Acme Laboratories, Square Pharmaceuticals, Beximco Pharmaceuticals, Incepta Pharmaceuticals; otherwise empty)\",\n" +
                    "  \"categoryName\": \"string (pick the closest match from: " + catList + ")\",\n" +
                    "  \"medicineTypeName\": \"string (pick the closest match from: " + typeList + ")\",\n" +
                    "  \"unitName\": \"string (pick the base retail selling unit from: " + unitList + " — use Piece for Tablet/Capsule, Bottle for Syrup/Suspension/Drops, Tube for Cream/Ointment, Sachet for Powder)\",\n" +
                    "  \"unitsPerStrip\": integer (standard tablets/capsules per blister strip in Bangladesh, e.g. 10 for Napa/Ace/Seclo, 15 for Monas 10mg, 6 for Azithromycin; use 1 for Syrup/Bottle/Cream/Inhaler),\n" +
                    "  \"stripsPerBox\": integer (standard strips per commercial box in Bangladesh, e.g. 10 for Napa/Seclo, 2 for Monas 10mg, 3 for Fexo; use 1 if sold per bottle/tube/piece without strips)\n" +
                    "}";

                var userQuery = string.IsNullOrWhiteSpace(strength)
                    ? $"Medicine: {medicineName.Trim()}"
                    : $"Medicine: {medicineName.Trim()} | Strength: {strength.Trim()}";

                var payload = new GeminiRequest
                {
                    SystemInstruction = new GeminiContent
                    {
                        Parts = new List<GeminiPart> { new() { Text = systemPrompt } }
                    },
                    Contents = new List<GeminiContent>
                    {
                        new()
                        {
                            Role = "user",
                            Parts = new List<GeminiPart> { new() { Text = userQuery } }
                        }
                    },
                    GenerationConfig = new GeminiGenerationConfig
                    {
                        Temperature = 0.1,
                        MaxOutputTokens = 400,
                        ResponseMimeType = "application/json"
                    }
                };

                var (ok, replyText, error) = await SendGeminiRequestAsync(apiKey, payload, cancellationToken);
                if (!ok)
                    return new MedicineAutoFillResult { Success = false, Error = error };

                var cleanJson = StripMarkdownJson(replyText!);
                var parsed = JsonSerializer.Deserialize<MedicineAutoFillResult>(cleanJson, JsonOptions);
                if (parsed == null)
                    return new MedicineAutoFillResult { Success = false, Error = "Could not parse AI response." };

                parsed.Success = true;
                parsed.UnitsPerStrip = Math.Clamp(parsed.UnitsPerStrip <= 0 ? 1 : parsed.UnitsPerStrip, 1, 1000);
                parsed.StripsPerBox = Math.Clamp(parsed.StripsPerBox <= 0 ? 1 : parsed.StripsPerBox, 1, 1000);
                return parsed;
            }
            catch (TaskCanceledException)
            {
                return new MedicineAutoFillResult { Success = false, Error = "AI request timed out. Please try again." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to auto-fill medicine details via Gemini.");
                return new MedicineAutoFillResult { Success = false, Error = "Could not auto-fill medicine details right now." };
            }
        }

        private async Task<(bool Ok, string? ReplyText, string? Error)> SendGeminiRequestAsync(
            string apiKey,
            GeminiRequest payload,
            CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(35);

            var modelsToTry = await ResolveAvailableModelsAsync(client, apiKey, cancellationToken);
            string? lastError = null;

            foreach (var model in modelsToTry)
            {
                var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(apiKey)}";
                var jsonBody = JsonSerializer.Serialize(payload, JsonOptions);

                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, endpoint)
                {
                    Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
                };

                using var response = await client.SendAsync(requestMessage, cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.StatusCode is HttpStatusCode.NotFound
                    or HttpStatusCode.TooManyRequests
                    or HttpStatusCode.ServiceUnavailable
                    or HttpStatusCode.InternalServerError
                    or HttpStatusCode.BadGateway
                    or HttpStatusCode.GatewayTimeout)
                {
                    _logger.LogWarning("Gemini transient/unavailable status ({StatusCode}) on model {Model}", response.StatusCode, model);
                    lastError = ExtractApiErrorMessage(responseBody)
                        ?? $"Model '{model}' is temporarily busy ({(int)response.StatusCode}).";
                    await Task.Delay(300, cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var apiMessage = ExtractApiErrorMessage(responseBody);
                    if (response.StatusCode == HttpStatusCode.BadRequest &&
                        apiMessage != null &&
                        !apiMessage.Contains("API key", StringComparison.OrdinalIgnoreCase))
                    {
                        lastError = apiMessage;
                        continue;
                    }

                    return (false, null, apiMessage ?? $"Gemini service returned status {(int)response.StatusCode}.");
                }

                var parsed = JsonSerializer.Deserialize<GeminiResponse>(responseBody, JsonOptions);
                var replyText = parsed?.Candidates?
                    .FirstOrDefault()?.Content?.Parts?
                    .Select(p => p.Text)
                    .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

                if (string.IsNullOrWhiteSpace(replyText))
                {
                    lastError = "The AI model returned an empty response.";
                    continue;
                }

                _cache.Set(WorkingModelCacheKey, model, TimeSpan.FromMinutes(30));
                return (true, replyText, null);
            }

            return (false, null, lastError ?? "All Gemini models are temporarily busy. Please try again in a few seconds.");
        }

        private static string StripMarkdownJson(string text)
        {
            var trimmed = text.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                var firstNewLine = trimmed.IndexOf('\n');
                if (firstNewLine >= 0)
                    trimmed = trimmed[(firstNewLine + 1)..];
                if (trimmed.EndsWith("```", StringComparison.Ordinal))
                    trimmed = trimmed[..^3];
            }
            return trimmed.Trim();
        }

        private async Task<List<string>> ResolveAvailableModelsAsync(
            HttpClient client,
            string apiKey,
            CancellationToken cancellationToken)
        {
            var candidates = new List<string>();

            var configuredModel = _configuration["Gemini:Model"];
            if (!string.IsNullOrWhiteSpace(configuredModel))
                candidates.Add(configuredModel.Trim());

            if (_cache.TryGetValue(WorkingModelCacheKey, out string? cachedModel) &&
                !string.IsNullOrWhiteSpace(cachedModel))
                candidates.Add(cachedModel);

            candidates.Add("gemini-2.5-flash");
            candidates.Add("gemini-2.5-flash-lite");
            candidates.Add("gemini-flash-lite-latest");
            candidates.Add("gemini-flash-latest");

            try
            {
                var listUrl = $"https://generativelanguage.googleapis.com/v1beta/models?key={Uri.EscapeDataString(apiKey)}";
                using var listResponse = await client.GetAsync(listUrl, cancellationToken);

                if (listResponse.IsSuccessStatusCode)
                {
                    var listJson = await listResponse.Content.ReadAsStringAsync(cancellationToken);
                    var modelList = JsonSerializer.Deserialize<GeminiModelListResponse>(listJson, JsonOptions);

                    if (modelList?.Models != null)
                    {
                        var supported = modelList.Models
                            .Where(m => !string.IsNullOrWhiteSpace(m.Name)
                                        && m.SupportedGenerationMethods != null
                                        && m.SupportedGenerationMethods.Any(g => string.Equals(g, "generateContent", StringComparison.OrdinalIgnoreCase)))
                            .Select(m => m.Name!.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                                ? m.Name["models/".Length..]
                                : m.Name!)
                            .Where(name => name.Contains("gemini", StringComparison.OrdinalIgnoreCase)
                                           && name.Contains("flash", StringComparison.OrdinalIgnoreCase)
                                           && !name.Contains("preview", StringComparison.OrdinalIgnoreCase)
                                           && !name.Contains("exp", StringComparison.OrdinalIgnoreCase)
                                           && !name.Contains("image", StringComparison.OrdinalIgnoreCase)
                                           && !name.Contains("tts", StringComparison.OrdinalIgnoreCase))
                            .ToList();

                        candidates.AddRange(supported);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not fetch dynamic Gemini model list; using default Flash fallback list.");
            }

            return candidates.Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList();
        }

        private static string? ExtractApiErrorMessage(string responseBody)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                if (doc.RootElement.TryGetProperty("error", out var errorObj) &&
                    errorObj.TryGetProperty("message", out var msgProp))
                {
                    return msgProp.GetString();
                }
            }
            catch { }

            return null;
        }

        private string? GetApiKey()
        {
            return _configuration["Gemini:ApiKey"]
                ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        }

        private async Task<string> BuildLivePharmacyContextAsync(
            string currentUserName,
            string currentUsernameKey,
            string currentRole,
            bool isAdmin,
            CancellationToken cancellationToken)
        {
            var shop = await _settings.GetAsync();
            var currency = shop.CurrencySymbol;

            var localNow = DateTime.Now;
            var localToday = localNow.Date;
            var todayDateOnly = DateOnly.FromDateTime(localToday);
            var expiryLimitDate = todayDateOnly.AddDays(shop.ExpiryAlertDays);

            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTomorrowStart = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            var utcSevenDaysStart = DateTime.SpecifyKind(localToday.AddDays(-6), DateTimeKind.Local).ToUniversalTime();

            var medicines = await _db.Medicines
                .AsNoTracking()
                .Where(m => m.IsActive)
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.Strength,
                    m.SellingPrice,
                    CategoryName = m.Category != null ? m.Category.Name : "Uncategorized",
                    GenericName = m.Generic != null ? m.Generic.Name : "N/A",
                    ManufacturerName = m.Manufacturer != null ? m.Manufacturer.Name : "N/A",
                    UnitName = m.Unit != null ? m.Unit.Name : "Unit",
                    ValidStock = m.Batches
                        .Where(b => b.Quantity > 0 && b.ExpiryDate >= todayDateOnly)
                        .Sum(b => (int?)b.Quantity) ?? 0,
                    ValidCostValue = m.Batches
                        .Where(b => b.Quantity > 0 && b.ExpiryDate >= todayDateOnly)
                        .Sum(b => (decimal?)(b.Quantity * b.PurchasePrice)) ?? 0m
                })
                .OrderBy(m => m.Name)
                .ToListAsync(cancellationToken);

            var expiryBatches = await _db.StockBatches
                .AsNoTracking()
                .Where(b => b.Quantity > 0 && b.Medicine != null && b.Medicine.IsActive && b.ExpiryDate <= expiryLimitDate)
                .OrderBy(b => b.ExpiryDate)
                .Select(b => new
                {
                    MedicineName = b.Medicine!.Name,
                    Strength = b.Medicine.Strength,
                    b.BatchNumber,
                    b.ExpiryDate,
                    b.Quantity
                })
                .Take(25)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("=== LIVE PHARMACY SNAPSHOT ===");
            sb.AppendLine($"Timestamp: {localNow:yyyy-MM-dd hh:mm tt}");
            sb.AppendLine($"User: {currentUserName} | Role: {currentRole} | AccessLevel: {(isAdmin ? "ADMIN" : "CASHIER_RESTRICTED")}");
            sb.AppendLine($"Shop: {shop.ShopName} | Currency: {currency} | Low Stock Limit: {shop.LowStockLimit} | Expiry Window: {shop.ExpiryAlertDays}d");
            sb.AppendLine();

            if (isAdmin)
            {
                var recentSales = await _db.Sales
                    .AsNoTracking()
                    .Where(s => s.SaleDate >= utcSevenDaysStart && s.SaleDate < utcTomorrowStart)
                    .Select(s => new
                    {
                        s.SaleDate,
                        s.GrandTotal,
                        PaymentMethod = s.PaymentMethod != null ? s.PaymentMethod.Name : "Cash"
                    })
                    .ToListAsync(cancellationToken);

                var todaySales = recentSales
                    .Where(s => s.SaleDate >= utcTodayStart && s.SaleDate < utcTomorrowStart)
                    .ToList();

                sb.AppendLine("--- STORE-WIDE SALES SUMMARY (ADMIN ONLY) ---");
                sb.AppendLine($"Today Total Sales: {currency}{todaySales.Sum(s => s.GrandTotal):N2} ({todaySales.Count} invoice(s))");
                sb.AppendLine($"Last 7 Days Total Sales: {currency}{recentSales.Sum(s => s.GrandTotal):N2} ({recentSales.Count} invoice(s))");
                sb.AppendLine();

                sb.AppendLine("--- INVENTORY & FINANCIAL VALUATION (ADMIN ONLY) ---");
                sb.AppendLine($"Active Medicines: {medicines.Count} | Total Valid Stock: {medicines.Sum(m => m.ValidStock)}");
                sb.AppendLine($"Cost Value: {currency}{medicines.Sum(m => m.ValidCostValue):N2} | Retail Value: {currency}{medicines.Sum(m => m.ValidStock * m.SellingPrice):N2}");
                sb.AppendLine();
            }
            else
            {
                var myTodaySales = await _db.Sales
                    .AsNoTracking()
                    .Where(s => s.SaleDate >= utcTodayStart && s.SaleDate < utcTomorrowStart && s.CreatedBy == currentUsernameKey)
                    .Select(s => s.GrandTotal)
                    .ToListAsync(cancellationToken);

                sb.AppendLine("--- PERSONAL COUNTER SUMMARY (CASHIER SCOPE) ---");
                sb.AppendLine($"My Own Sales Today: {currency}{myTodaySales.Sum():N2} ({myTodaySales.Count} invoice(s) created by me)");
                sb.AppendLine("Store-wide sales & cost valuation: [RESTRICTED - DO NOT DISCLOSE]");
                sb.AppendLine();
            }

            var lowStock = medicines.Where(m => m.ValidStock <= shop.LowStockLimit).OrderBy(m => m.ValidStock).ToList();
            sb.AppendLine($"--- LOW / OUT OF STOCK ({lowStock.Count}) ---");
            foreach (var item in lowStock.Take(25))
            {
                var label = string.IsNullOrWhiteSpace(item.Strength) ? item.Name : $"{item.Name} {item.Strength}";
                sb.AppendLine($"- {label} | Generic: {item.GenericName} | Stock: {item.ValidStock} {item.UnitName} | Retail Price: {currency}{item.SellingPrice:N2}");
            }
            sb.AppendLine();

            sb.AppendLine($"--- EXPIRED / EXPIRING SOON ({expiryBatches.Count}) ---");
            foreach (var batch in expiryBatches)
            {
                var label = string.IsNullOrWhiteSpace(batch.Strength) ? batch.MedicineName : $"{batch.MedicineName} {batch.Strength}";
                var daysLeft = batch.ExpiryDate.DayNumber - todayDateOnly.DayNumber;
                var status = daysLeft < 0 ? $"EXPIRED ({Math.Abs(daysLeft)}d ago)" : $"Expires in {daysLeft}d";
                sb.AppendLine($"- {label} | Batch: {batch.BatchNumber} | Expiry: {batch.ExpiryDate:yyyy-MM-dd} ({status}) | Qty: {batch.Quantity}");
            }
            sb.AppendLine();

            sb.AppendLine("--- ACTIVE MEDICINE CATALOG ---");
            foreach (var med in medicines.Take(120))
            {
                var label = string.IsNullOrWhiteSpace(med.Strength) ? med.Name : $"{med.Name} {med.Strength}";
                sb.AppendLine($"- {label} | Generic: {med.GenericName} | Maker: {med.ManufacturerName} | Stock: {med.ValidStock} {med.UnitName} | Retail Price: {currency}{med.SellingPrice:N2}");
            }

            return sb.ToString();
        }

        private sealed class GeminiModelListResponse
        {
            [JsonPropertyName("models")]
            public List<GeminiModelInfo>? Models { get; set; }
        }

        private sealed class GeminiModelInfo
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("supportedGenerationMethods")]
            public List<string>? SupportedGenerationMethods { get; set; }
        }

        private sealed class GeminiRequest
        {
            [JsonPropertyName("system_instruction")]
            public GeminiContent? SystemInstruction { get; set; }

            [JsonPropertyName("contents")]
            public List<GeminiContent> Contents { get; set; } = new();

            [JsonPropertyName("generationConfig")]
            public GeminiGenerationConfig? GenerationConfig { get; set; }
        }

        private sealed class GeminiContent
        {
            [JsonPropertyName("role")]
            public string? Role { get; set; }

            [JsonPropertyName("parts")]
            public List<GeminiPart> Parts { get; set; } = new();
        }

        private sealed class GeminiPart
        {
            [JsonPropertyName("text")]
            public string? Text { get; set; }
        }

        private sealed class GeminiGenerationConfig
        {
            [JsonPropertyName("temperature")]
            public double Temperature { get; set; }

            [JsonPropertyName("maxOutputTokens")]
            public int MaxOutputTokens { get; set; }

            [JsonPropertyName("responseMimeType")]
            public string? ResponseMimeType { get; set; }
        }

        private sealed class GeminiResponse
        {
            [JsonPropertyName("candidates")]
            public List<GeminiCandidate>? Candidates { get; set; }
        }

        private sealed class GeminiCandidate
        {
            [JsonPropertyName("content")]
            public GeminiContent? Content { get; set; }
        }
    }
}