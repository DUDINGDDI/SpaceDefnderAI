# SpaceDefenderAI

> **Note:** SpaceDefenderAI is an AI-powered retro space defense game inspired by classic space invaders, built with .NET 9 and modern AI integration capabilities.

**SpaceDefenderAI** is an AI-powered Space Defense game for .NET 9, designed to showcase how modern AI models can intelligently play classic arcade-style games. The solution allows you to run the game with cloud-based AI models (via Azure OpenAI), which analyze the game state and predict the next best action to maximize survival and score.

![SpaceDefenderAI Demo](./images/demo.gif)

## Features

- 🚀 Classic space defense gameplay with modern AI integration
- 🤖 AI-powered gameplay using Azure OpenAI
- 🎮 Three difficulty levels (Easy, Normal, Hard)
- 🎯 Real-time game state analysis and decision making
- 📊 Performance tracking and score system
- 🎨 Retro ASCII art graphics with color support

## Solution Structure

- **SpaceDefenderAI.Console**: Main console game project handling game initialization, user input, and the main game loop
- **SpaceDefenderAI.GameEngine**: Core game logic including entities (Player, Enemy, Bullet), collision detection, and game state management
- **SpaceDefenderAI.AIProvider**: AI integration layer for connecting to Azure OpenAI and processing game decisions
- **SpaceDefenderAI.Utils**: Utility classes for console management, math operations, and performance tracking

## Requirements

- [.NET 9 or newer](https://dotnet.microsoft.com/download/)
- **For AI functionality:**
  - Access to Azure OpenAI with a deployed chat model (GPT-4 recommended)
  - Azure AI endpoint, model name, and API key

## Setup

### 1. Clone the repository

```bash
git clone <repository-url>
cd SpaceDefenderAI
```

### 2. Configure Azure OpenAI

Set up [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) for the Console project:

```bash
cd SpaceDefenderAI.Console
dotnet user-secrets set "AZURE_OPENAI_ENDPOINT" "<your-azure-openai-endpoint>"
dotnet user-secrets set "AZURE_OPENAI_MODEL" "<your-deployed-model-name>"
dotnet user-secrets set "AZURE_OPENAI_APIKEY" "<your-api-key>"
```

### 3. Build and run the game

```bash
# From the solution root directory
dotnet build
cd SpaceDefenderAI.Console
dotnet run
```

## Gameplay

### Controls

| Key(s)                | Action                                              |
|-----------------------|-----------------------------------------------------|
| **LEFT / RIGHT Arrows** | Move your ship left or right                        |
| **SPACE**             | Fire bullets at enemies                            |
| **A**                 | Toggle AI mode ON/OFF                              |
| **Q**                 | Quit the game                                      |
| **1 / 2 / 3**         | Select difficulty at startup (Easy/Normal/Hard)    |
| **ENTER**             | Start with Normal difficulty                        |

### Game Objectives

- **Survive**: Avoid enemy ships and bullets
- **Score Points**: Destroy enemies to earn points (higher health enemies = more points)
- **Win Condition**: Reach 1000 × difficulty level points to achieve victory
- **Health Management**: Start with 100 health, lose health when hit by enemies or bullets

### AI Mode

When AI mode is activated:
- The AI analyzes the current game state every 100ms
- Game state includes player position, enemy positions, bullet locations, and health status
- AI makes strategic decisions to maximize survival and score
- The AI will automatically move and fire based on optimal strategies
- You can toggle between manual and AI control at any time during gameplay

## How the AI Works

1. **Game State Analysis**: The AI receives a text representation of the current game state including:
   - Player position and health
   - All enemy positions and their health
   - Active bullet positions and directions
   - Screen boundaries and safe zones

2. **Decision Making**: Using Azure OpenAI, the AI processes the game state and returns one of four actions:
   - `MoveLeft`: Move the player ship left
   - `MoveRight`: Move the player ship right
   - `Fire`: Shoot a bullet
   - `None`: Take no action

3. **Strategic Behavior**: The AI is programmed to:
   - Prioritize survival over aggressive scoring
   - Target enemies when aligned
   - Avoid collision paths
   - Maintain safe positioning
   - Manage firing rate efficiently

## Game Mechanics

- **Enemy Spawning**: Enemies spawn at the top of the screen with random positions and health
- **Difficulty Scaling**: Higher difficulty levels feature:
  - Faster enemy spawn rates
  - Enemies with more health
  - Increased enemy fire rates
  - Higher victory score requirements
- **Collision System**: Precise collision detection between all game objects
- **Health System**: Player starts with 100 health, loses 10 health per hit

## Customization

### Adding New AI Providers

Implement the `IAIActionProvider` interface to add support for other AI services:

```csharp
public class CustomAIProvider : IAIActionProvider
{
    public async Task<GameAction> GetNextActionAsync(string gameFrame, GameState gameState)
    {
        // Your AI logic here
        return GameAction.Fire;
    }
}
```

### Modifying Game Difficulty

Edit the game parameters in `GameEngine.cs`:
- Spawn rates
- Enemy health ranges
- Victory conditions
- Player movement speed

## Architecture

The solution follows a modular architecture:

```
SpaceDefenderAI/
├── SpaceDefenderAI.Console/          # Entry point and UI
├── SpaceDefenderAI.GameEngine/       # Core game logic
├── SpaceDefenderAI.AIProvider/       # AI integration
└── SpaceDefenderAI.Utils/           # Shared utilities
```

## Performance

- **Target FPS**: 20 FPS for smooth gameplay
- **AI Response Time**: ~100ms decision intervals
- **Memory Usage**: Optimized for console applications
- **Compatibility**: Works on Windows, macOS, and Linux

## Troubleshooting

### Common Issues

1. **AI not working**: Verify your Azure OpenAI configuration and API key
2. **Console display issues**: Ensure your terminal supports color output and has adequate size
3. **Build errors**: Confirm you have .NET 9 SDK installed

### Configuration Verification

Test your Azure OpenAI configuration:

```bash
dotnet user-secrets list
```

## Future Enhancements

- Support for additional AI providers (OpenAI, Anthropic, local models)
- Save/load high scores
- Multiplayer support
- Sound effects integration
- Enhanced graphics and animations

## Contributing

Contributions are welcome! Please feel free to submit pull requests or create issues for bugs and feature requests.

## License

This project is licensed under the MIT License.

---

**Happy Defending! 🚀**

Built with ❤️ using .NET 9 and Azure OpenAI