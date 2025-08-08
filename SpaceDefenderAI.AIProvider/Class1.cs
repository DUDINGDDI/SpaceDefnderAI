using SpaceDefenderAI.GameEngine;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace SpaceDefenderAI.AIProvider;

public interface IAIActionProvider
{
    Task<GameAction> GetNextActionAsync(string gameFrame, GameState gameState);
}

public class AzureOpenAIProvider : IAIActionProvider
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string? _endpoint;
    private readonly string? _apiKey;
    private readonly string? _model;

    public AzureOpenAIProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _endpoint = _configuration["AZURE_OPENAI_ENDPOINT"];
        _apiKey = _configuration["AZURE_OPENAI_APIKEY"];
        _model = _configuration["AZURE_OPENAI_MODEL"] ?? "gpt-4";
    }

    public async Task<GameAction> GetNextActionAsync(string gameFrame, GameState gameState)
    {
        if (string.IsNullOrEmpty(_endpoint) || string.IsNullOrEmpty(_apiKey))
        {
            return GetRandomAction(gameState);
        }

        try
        {
            var prompt = BuildPrompt(gameFrame, gameState);
            var response = await CallAzureOpenAIAsync(prompt);
            return ParseActionFromResponse(response);
        }
        catch (Exception)
        {
            return GetRandomAction(gameState);
        }
    }

    private string BuildPrompt(string gameFrame, GameState gameState)
    {
        return $@"You are an AI playing a space defense game. Analyze the current game state and decide the best action.

Game State:
{gameFrame}

Screen dimensions: {gameState.ScreenWidth}x{gameState.ScreenHeight}
Player health: {gameState.Player.Health}
Player score: {gameState.Player.Score}

Available actions:
- MoveLeft: Move player ship to the left
- MoveRight: Move player ship to the right  
- Fire: Shoot a bullet
- None: Do nothing

Strategy:
1. Avoid enemy bullets and ships
2. Fire at enemies when aligned
3. Maximize score while staying alive
4. Keep player ship in safe positions

Respond with only one word: MoveLeft, MoveRight, Fire, or None";
    }

    private async Task<string> CallAzureOpenAIAsync(string prompt)
    {
        var requestBody = new
        {
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            max_tokens = 10,
            temperature = 0.3
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("api-key", _apiKey);

        var response = await _httpClient.PostAsync($"{_endpoint}/openai/deployments/{_model}/chat/completions?api-version=2024-02-15-preview", content);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<JsonElement>(responseContent);
        
        return responseData.GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "None";
    }

    private GameAction ParseActionFromResponse(string response)
    {
        var action = response.Trim().ToLowerInvariant();
        return action switch
        {
            "moveleft" or "left" => GameAction.MoveLeft,
            "moveright" or "right" => GameAction.MoveRight,
            "fire" or "shoot" => GameAction.Fire,
            _ => GameAction.None
        };
    }

    private GameAction GetRandomAction(GameState gameState)
    {
        var random = new Random();
        var actions = new[] { GameAction.MoveLeft, GameAction.MoveRight, GameAction.Fire, GameAction.None };
        
        // 플레이어와 수직선상에 있는 적이 있으면 발사
        if (gameState.Enemies.Any(e => Math.Abs(e.Position.X + e.Width/2 - (gameState.Player.Position.X + 1)) < 2 && 
                                       e.Position.Y < gameState.Player.Position.Y))
        {
            return GameAction.Fire;
        }

        // 적 총알이 가까이 있으면 회피
        var dangerousBullets = gameState.Bullets.Where(b => !b.IsPlayerBullet && 
            Math.Abs(b.Position.X - gameState.Player.Position.X) < 3 && 
            b.Position.Y > gameState.Player.Position.Y - 5).ToList();
            
        if (dangerousBullets.Any())
        {
            var bullet = dangerousBullets.First();
            return bullet.Position.X > gameState.Player.Position.X ? GameAction.MoveLeft : GameAction.MoveRight;
        }

        // 화면 경계에서 멀어지기
        if (gameState.Player.Position.X < 10)
            return GameAction.MoveRight;
        if (gameState.Player.Position.X > gameState.ScreenWidth - 10)
            return GameAction.MoveLeft;

        // 가장 가까운 적을 향해 이동하거나 발사
        var nearestEnemy = gameState.Enemies.OrderBy(e => 
            Math.Abs(e.Position.X + e.Width/2 - (gameState.Player.Position.X + 1))).FirstOrDefault();
            
        if (nearestEnemy != null)
        {
            var enemyCenter = nearestEnemy.Position.X + nearestEnemy.Width / 2;
            var playerCenter = gameState.Player.Position.X + 1;
            
            if (Math.Abs(enemyCenter - playerCenter) < 2)
            {
                return GameAction.Fire;
            }
            else if (enemyCenter > playerCenter && gameState.Player.Position.X < gameState.ScreenWidth - 10)
            {
                return GameAction.MoveRight;
            }
            else if (enemyCenter < playerCenter && gameState.Player.Position.X > 10)
            {
                return GameAction.MoveLeft;
            }
        }

        return actions[random.Next(actions.Length)];
    }
}
