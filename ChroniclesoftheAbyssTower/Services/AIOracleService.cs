using System.Text;
using System.Text.Json;
using ChroniclesoftheAbyssTower.Helpers;
using ChroniclesoftheAbyssTower.Models;

namespace ChroniclesoftheAbyssTower.Services
{
    /// <summary>
    /// Connects the game state to an AI platform and stores the latest advice in SQLite.
    /// </summary>
    public class AIOracleService
    {
        private const string ApiKeyPreferenceKey = "pref_gemini_api_key";
        private const string DefaultModelName = "gemini-2.5-flash-lite";
        private static readonly Uri GenerateContentEndpoint = new($"https://generativelanguage.googleapis.com/v1beta/models/{DefaultModelName}:generateContent");

        private readonly DatabaseService _databaseService;
        private readonly PlayerService _playerService;
        private readonly InventoryService _inventoryService;
        private readonly JournalService _journalService;
        private readonly StoryService _storyService;
        private readonly HttpClient _httpClient;

        public AIOracleService(
            DatabaseService databaseService,
            PlayerService playerService,
            InventoryService inventoryService,
            JournalService journalService,
            StoryService storyService)
        {
            _databaseService = databaseService;
            _playerService = playerService;
            _inventoryService = inventoryService;
            _journalService = journalService;
            _storyService = storyService;
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        public string ApiKey
        {
            get => Preferences.Default.Get(ApiKeyPreferenceKey, string.Empty);
            set => Preferences.Default.Set(ApiKeyPreferenceKey, value.Trim());
        }

        public async Task<AIOracleAdvice?> GetLatestAdviceAsync(int playerId)
        {
            var conn = await _databaseService.GetConnectionAsync();
            return await conn.Table<AIOracleAdvice>()
                .Where(a => a.PlayerId == playerId)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public async Task<AIOracleAdvice> GenerateAdviceAsync()
        {
            if (string.IsNullOrWhiteSpace(ApiKey))
                throw new InvalidOperationException("กรุณาใส่ Gemini API Key ก่อนขอคำทำนาย");

            var player = await _playerService.GetActivePlayerAsync()
                ?? throw new InvalidOperationException("กรุณาเริ่มเกมหรือเล่นต่อก่อนใช้งาน AI Oracle");

            var inventory = await _inventoryService.GetByPlayerAsync(player.PlayerId);
            var journals = await _journalService.GetByPlayerAsync(player.PlayerId);
            var currentEvent = await _storyService.GetCurrentFloorEventAsync(player);
            var requestSummary = BuildRequestSummary(player, inventory, journals, currentEvent);
            var adviceText = await RequestAdviceFromGeminiAsync(requestSummary);

            var advice = new AIOracleAdvice
            {
                PlayerId = player.PlayerId,
                RequestSummary = requestSummary,
                AdviceText = adviceText,
                ModelName = DefaultModelName,
                CreatedAt = DateTime.UtcNow
            };

            var conn = await _databaseService.GetConnectionAsync();
            await conn.InsertAsync(advice);
            return advice;
        }

        private static string BuildRequestSummary(
            Player player,
            List<InventoryItem> inventory,
            List<Journal> journals,
            StoryEvent? currentEvent)
        {
            var items = inventory.Count == 0
                ? "No items"
                : string.Join(", ", inventory.Take(12).Select(i => $"{i.DisplayName} x{i.Quantity}"));

            var storyJournals = journals
                .Where(j => j.JournalType == JournalType.Story)
                .OrderByDescending(j => j.FloorNumber)
                .Take(5)
                .Select(j => $"Floor {j.FloorNumber}: {j.Title}");

            var journalText = storyJournals.Any()
                ? string.Join("; ", storyJournals)
                : "No story journals unlocked";

            var eventContext = currentEvent == null
                ? "Current floor event: Not loaded"
                : BuildEventContext(currentEvent);

            return $"""
                   Player: {player.PlayerName}
                   Floor: {player.CurrentFloor}/{AppConstants.TotalFloors}
                   Highest Floor: {player.HighestFloor}
                   HP: {player.Hp}/{player.MaxHp}
                   Level: {player.Level}
                   EXP: {player.Experience}
                   Attack: {player.Attack}
                   Defense: {player.Defense}
                   Gold: {player.Gold}
                   Choices Made: {player.TotalChoicesMade}
                   Inventory: {items}
                   Story Journals: {journalText}
                   {eventContext}
                   """;
        }

        private static string BuildEventContext(StoryEvent currentEvent)
        {
            var choices = currentEvent.Choices.Count == 0
                ? "No available choices"
                : string.Join("\n", currentEvent.Choices.Select((choice, index) =>
                    $"{index + 1}. {choice.Text}{FormatChoiceConditions(choice)}"));

            var bossText = !string.IsNullOrWhiteSpace(currentEvent.BossName)
                ? $"\nBoss: {currentEvent.BossName}, HP {currentEvent.BossHp}, Attack {currentEvent.BossAttack}"
                : string.Empty;

            return $"""
                   Current Floor Event:
                   Title: {currentEvent.Title}
                   Type: {currentEvent.EventType}
                   Narrative: {currentEvent.Narrative}
                   Is Final Floor: {currentEvent.IsFinalFloor}
                   {bossText}
                   Available Choices:
                   {choices}
                   """;
        }

        private static string FormatChoiceConditions(StoryChoice choice)
        {
            var notes = new List<string>();

            AddNote(notes, "requires", choice.RequiresItem);
            AddNotes(notes, "requires", choice.RequiresItems);
            AddNote(notes, "uses", choice.RequiredItem);
            AddNotes(notes, "uses", choice.RequiredItems);
            AddNote(notes, "needs but does not consume", choice.RequiredItemNoConsume);
            AddNote(notes, "blocked by", choice.BlockedByItem);
            AddNotes(notes, "blocked by", choice.BlockedByItems);
            AddNote(notes, "rewards", choice.ItemReward);

            if (choice.HpDelta != 0)
                notes.Add($"HP {(choice.HpDelta > 0 ? "+" : "")}{choice.HpDelta}");
            if (choice.GoldDelta != 0)
                notes.Add($"Gold {(choice.GoldDelta > 0 ? "+" : "")}{choice.GoldDelta}");
            if (choice.ExpDelta > 0)
                notes.Add($"EXP +{choice.ExpDelta}");
            if (!string.IsNullOrWhiteSpace(choice.EndingType))
                notes.Add($"ending {choice.EndingType}");

            return notes.Count == 0 ? string.Empty : $" ({string.Join(", ", notes)})";
        }

        private static void AddNote(List<string> notes, string label, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                notes.Add($"{label} {value}");
        }

        private static void AddNotes(List<string> notes, string label, List<string>? values)
        {
            if (values is { Count: > 0 })
                notes.Add($"{label} {string.Join(" + ", values)}");
        }

        private async Task<string> RequestAdviceFromGeminiAsync(string requestSummary)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, GenerateContentEndpoint);
            request.Headers.Add("x-goog-api-key", ApiKey);

            var payload = new
            {
                systemInstruction = new
                {
                    parts = new object[]
                    {
                        new
                        {
                            text = """
                                   You are the AI Oracle for a dark fantasy text RPG.
                                   Give practical, non-spoiler advice in Thai using only the current game data.
                                   Focus on the Current Floor Event, its Event Type, and the Available Choices.
                                   If the type is Shop, advise about buying, saving gold, item value, or avoiding waste.
                                   If the type is Trap, advise about risk, HP loss, and safer choices.
                                   If the type is Combat or Boss, advise about HP, useful items, and survival.
                                   If the type is Junction, advise about route risk and choice tradeoffs.
                                   If the type is Story or Healing, advise about lore, resources, and safe progression.
                                   Do not recommend systems that do not exist in this game, such as crafting, upgrading weapons, changing equipment, party members, quests outside the listed choices, or buying items not shown in the choices.
                                   Do not spoil future floors or endings.
                                   Do not use Markdown symbols such as *, **, #, or bullet markup.
                                   Return exactly this plain-text format:
                                   คำแนะนำ 1: ...
                                   คำแนะนำ 2: ...
                                   คำแนะนำ 3: ...
                                   คำเตือน: ...
                                   """
                        }
                    }
                },
                contents = new object[]
                {
                    new
                    {
                        role = "user",
                        parts = new object[]
                        {
                            new
                            {
                                text = requestSummary
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    maxOutputTokens = 350,
                    temperature = 0.7
                }
            };

            var json = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request);
            var responseText = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(GetThaiApiErrorMessage((int)response.StatusCode, responseText));

            return ExtractOutputText(responseText);
        }

        private static string GetThaiApiErrorMessage(int statusCode, string responseText)
        {
            if (!string.IsNullOrWhiteSpace(responseText) &&
                responseText.Contains("quota", StringComparison.OrdinalIgnoreCase))
            {
                return "ใช้งานเกินโควตาฟรีของ Gemini หรือ project ยังไม่มี quota เพียงพอ กรุณารอสักครู่แล้วลองใหม่";
            }

            return statusCode switch
            {
                400 => "คำขอส่งไปยัง Gemini ไม่ถูกต้อง กรุณาลองใหม่อีกครั้ง",
                401 => "Gemini API Key ไม่ถูกต้อง กรุณาตรวจสอบหรือสร้าง key ใหม่จาก Google AI Studio",
                403 => "API Key นี้ยังไม่มีสิทธิ์ใช้งาน Gemini API หรือ project ยังไม่ได้เปิดใช้งาน",
                404 => "ไม่พบรุ่น AI ที่ตั้งค่าไว้ กรุณาตรวจสอบ model ของ Gemini",
                429 => "ใช้งานเกินโควตาฟรีหรือกดถี่เกินไป กรุณารอสักครู่แล้วลองใหม่",
                >= 500 => "ระบบ Gemini ขัดข้องชั่วคราว กรุณาลองใหม่ภายหลัง",
                _ => $"เรียกใช้งาน Gemini ไม่สำเร็จ (รหัส {statusCode})"
            };
        }

        private static string ExtractOutputText(string responseText)
        {
            using var document = JsonDocument.Parse(responseText);
            var root = document.RootElement;

            if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array)
            {
                foreach (var candidate in candidates.EnumerateArray())
                {
                    if (!candidate.TryGetProperty("content", out var content) ||
                        content.ValueKind != JsonValueKind.Object ||
                        !content.TryGetProperty("parts", out var parts) ||
                        parts.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var text) &&
                            text.ValueKind == JsonValueKind.String &&
                            !string.IsNullOrWhiteSpace(text.GetString()))
                        {
                            return text.GetString()!.Trim();
                        }
                    }
                }
            }

            return "Gemini ส่งคำตอบกลับมาแล้ว แต่ระบบอ่านคำแนะนำไม่ได้ กรุณาลองใหม่อีกครั้ง";
        }
    }
}
