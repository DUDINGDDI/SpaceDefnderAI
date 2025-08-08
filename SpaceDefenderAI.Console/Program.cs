using SpaceDefenderAI.GameEngine;
using SpaceDefenderAI.AIProvider;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

try
{
    Console.Title = "Space Defender AI - Retro Space Defense Game";
    Console.CursorVisible = false;
    
    // 더 큰 콘솔 창 설정
    if (OperatingSystem.IsWindows())
    {
        Console.SetWindowSize(Math.Min(125, Console.LargestWindowWidth), 
                            Math.Min(45, Console.LargestWindowHeight));
        Console.SetBufferSize(125, 45);
    }
}
catch
{
    // Ignore console configuration errors in some environments
}

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

var services = new ServiceCollection();
services.AddSingleton<IConfiguration>(configuration);
services.AddHttpClient();
services.AddSingleton<IAIActionProvider, AzureOpenAIProvider>();

var serviceProvider = services.BuildServiceProvider();
var aiProvider = serviceProvider.GetRequiredService<IAIActionProvider>();

var game = new GameEngine(async (gameFrame, gameState) => await aiProvider.GetNextActionAsync(gameFrame, gameState));

ShowWelcomeScreen();

int difficulty = SelectDifficulty();

Console.Clear();
await game.StartGameAsync(difficulty);

static void ShowWelcomeScreen()
{
    Console.Clear();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════════╗
║                                                                  ║
║   ╔═╗╔═╗╔═╗╔═╗╔═╗  ╔╦╗╔═╗╔═╗╔═╗╔╗╔╔╦╗╔═╗╦═╗  ╔═╗╦            ║
║   ╚═╗╠═╝╠═╣║  ║╣    ║║║╣ ╠╣ ║╣ ║║║ ║║║╣ ╠╦╝  ╠═╣║            ║
║   ╚═╝╩  ╩ ╩╚═╝╚═╝  ═╩╝╚═╝╚  ╚═╝╝╚╝═╩╝╚═╝╩╚═  ╩ ╩╩            ║
║                                                                  ║
║            AI-Powered Retro Space Defense Game                   ║
║                                                                  ║
╚══════════════════════════════════════════════════════════════════╝
");
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("\n                    Select Difficulty Level:");
    Console.WriteLine("                    [1] Easy   [2] Normal   [3] Hard");
    Console.WriteLine("                    [ENTER] Start with Normal");
    Console.WriteLine("\n                    Controls in Game:");
    Console.WriteLine("                    ← → : Move Ship");
    Console.WriteLine("                    [SPACE] : Fire");
    Console.WriteLine("                    [A] : Toggle AI Mode");
    Console.WriteLine("                    [Q] : Quit");
}

static int SelectDifficulty()
{
    while (true)
    {
        var key = Console.ReadKey(true).Key;
        return key switch
        {
            ConsoleKey.D1 or ConsoleKey.NumPad1 => 1,
            ConsoleKey.D2 or ConsoleKey.NumPad2 or ConsoleKey.Enter => 2,
            ConsoleKey.D3 or ConsoleKey.NumPad3 => 3,
            _ => SelectDifficulty()
        };
    }
}
