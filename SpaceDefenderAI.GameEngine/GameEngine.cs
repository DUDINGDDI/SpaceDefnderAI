using System.Linq;

namespace SpaceDefenderAI.GameEngine;

public delegate Task<GameAction> AIActionDelegate(string gameFrame, GameState gameState);

public class GameEngine
{
    private readonly AIActionDelegate? _aiActionDelegate;
    private GameState _gameState;
    private bool _aiMode = false;
    private int _difficulty = 2;
    private Random _random = new();
    private DateTime _lastUpdate = DateTime.Now;
    private DateTime _lastEnemySpawn = DateTime.Now;

    public GameEngine(AIActionDelegate? aiActionDelegate = null)
    {
        _aiActionDelegate = aiActionDelegate;
        _gameState = new GameState();
    }

    public async Task StartGameAsync(int difficulty)
    {
        _difficulty = difficulty;
        _gameState = new GameState();
        Console.Clear();
        
        SpawnInitialEnemies();
        
        var gameLoop = Task.Run(async () => await GameLoopAsync());
        var inputLoop = Task.Run(InputLoopAsync);
        
        await Task.WhenAny(gameLoop, inputLoop);
        
        // 게임이 끝나면 반드시 게임오버 화면 표시
        ShowGameOverScreen();
    }

    private async Task GameLoopAsync()
    {
        try
        {
            while (!_gameState.GameOver && !_gameState.Victory)
            {
                var now = DateTime.Now;
                var deltaTime = (now - _lastUpdate).TotalMilliseconds;
                
                if (deltaTime >= 50) // 20 FPS
                {
                    UpdateGame();
                    RenderGame();
                    _lastUpdate = now;
                }
                
                if (_aiMode && deltaTime >= 100) // AI decision every 100ms
                {
                    await ProcessAIActionAsync();
                }
                
                await Task.Delay(10);
            }
        }
        catch (Exception ex)
        {
            // 예외 발생 시 게임 오버 상태로 설정 (화면은 StartGameAsync에서 표시)
            _gameState.GameOver = true;
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Game Error: {ex.Message}");
            Console.WriteLine("게임이 오류로 인해 종료되었습니다.");
        }
        
        // ShowGameOverScreen은 StartGameAsync에서 호출됨
    }

    private async Task InputLoopAsync()
    {
        while (!_gameState.GameOver && !_gameState.Victory)
        {
            if (Console.KeyAvailable)
            {
                var keyInfo = Console.ReadKey(true);
                ProcessInput(keyInfo.Key);
            }
            await Task.Delay(10);
        }
    }

    private void ProcessInput(ConsoleKey key)
    {
        if (_aiMode && key != ConsoleKey.A && key != ConsoleKey.Q)
            return;

        var action = key switch
        {
            ConsoleKey.LeftArrow => GameAction.MoveLeft,
            ConsoleKey.RightArrow => GameAction.MoveRight,
            ConsoleKey.Spacebar => GameAction.Fire,
            ConsoleKey.Q => GameAction.Quit,
            ConsoleKey.A => GameAction.None,
            _ => GameAction.None
        };

        if (key == ConsoleKey.A)
        {
            _aiMode = !_aiMode;
            ShowStatusMessage(_aiMode ? "AI Mode ON" : "AI Mode OFF");
            return;
        }

        ExecuteAction(action);
    }

    private async Task ProcessAIActionAsync()
    {
        if (_aiActionDelegate == null) return;

        try
        {
            var gameFrame = CaptureGameFrame();
            var action = await _aiActionDelegate(gameFrame, _gameState);
            ExecuteAction(action);
        }
        catch (Exception ex)
        {
            ShowStatusMessage($"AI Error: {ex.Message}");
        }
    }

    private string CaptureGameFrame()
    {
        var frame = new System.Text.StringBuilder();
        frame.AppendLine($"Player: ({_gameState.Player.Position.X}, {_gameState.Player.Position.Y})");
        frame.AppendLine($"Health: {_gameState.Player.Health}, Score: {_gameState.Player.Score}");
        frame.AppendLine($"Enemies: {_gameState.Enemies.Count}");
        foreach (var enemy in _gameState.Enemies.Take(5))
        {
            frame.AppendLine($"Enemy: ({enemy.Position.X}, {enemy.Position.Y})");
        }
        frame.AppendLine($"Bullets: {_gameState.Bullets.Count}");
        return frame.ToString();
    }

    private void ExecuteAction(GameAction action)
    {
        switch (action)
        {
            case GameAction.MoveLeft:
                if (_gameState.Player.Position.X > 2)
                    _gameState.Player.Position = _gameState.Player.Position with { X = _gameState.Player.Position.X - 3 }; // 더 빠른 이동
                break;
            case GameAction.MoveRight:
                if (_gameState.Player.Position.X < _gameState.ScreenWidth - _gameState.Player.Width - 2)
                    _gameState.Player.Position = _gameState.Player.Position with { X = _gameState.Player.Position.X + 3 }; // 더 빠른 이동
                break;
            case GameAction.Fire:
                if (_gameState.Player.CanShoot)
                {
                    _gameState.Bullets.Add(new Bullet(new Position(_gameState.Player.Position.X + 1, _gameState.Player.Position.Y - 1)));
                    _gameState.Player.LastShot = DateTime.Now;
                }
                break;
            case GameAction.Quit:
                _gameState.GameOver = true;
                break;
        }
    }

    private void UpdateGame()
    {
        UpdateBullets();
        UpdateEnemies();
        CheckCollisions();
        SpawnEnemies();
        CheckWinCondition();
    }

    private void UpdateBullets()
    {
        foreach (var bullet in _gameState.Bullets.ToList())
        {
            if (bullet.IsPlayerBullet)
            {
                // 플레이어 총알은 위로 1픽셀씩 이동 (충돌 감지 누락 방지)
                bullet.Position = bullet.Position with { Y = bullet.Position.Y - 1 };
                if (bullet.Position.Y < 0)
                    _gameState.Bullets.Remove(bullet);
            }
            else
            {
                // 적 총알은 아래로 1픽셀씩 이동
                bullet.Position = bullet.Position with { Y = bullet.Position.Y + 1 };
                if (bullet.Position.Y > _gameState.ScreenHeight)
                    _gameState.Bullets.Remove(bullet);
            }
        }
    }

    private void UpdateEnemies()
    {
        foreach (var enemy in _gameState.Enemies.ToList())
        {
            // 수직 이동 제거 - 적들은 아래로 내려오지 않음
            var newY = enemy.Position.Y; // Y 위치 고정
            
            // 수평 이동만 - 패턴에 따라 다르게 움직임
            var newX = CalculateEnemyHorizontalMovement(enemy);
            
            // 화면 경계 체크 및 방향 전환
            if (newX <= 0)
            {
                newX = 0;
                enemy.Direction = 1; // 오른쪽으로 방향 전환
            }
            else if (newX >= _gameState.ScreenWidth - enemy.Width) // 적 크기 고려
            {
                newX = _gameState.ScreenWidth - enemy.Width;
                enemy.Direction = -1; // 왼쪽으로 방향 전환
            }
            
            enemy.Position = enemy.Position with { X = newX, Y = newY };
            enemy.MovementCounter++;
            
            // 적 총알 발사 - 발사 빈도 증가
            var playerDistance = Math.Abs(enemy.Position.X + enemy.Width/2 - (_gameState.Player.Position.X + 1));
            var baseFireRate = 3 * _difficulty; // 1에서 3으로 증가
            var distanceMultiplier = playerDistance < 20 ? 3 : 1; // 거리가 가까우면 더 자주 발사
            var finalFireRate = baseFireRate * distanceMultiplier;
            
            if (_random.Next(0, 800) < finalFireRate) // 2000에서 800으로 변경 (발사 확률 2.5배 증가)
            {
                _gameState.Bullets.Add(new Bullet(new Position(enemy.Position.X + enemy.Width / 2, enemy.Position.Y + 1), false)); // 중앙에서 발사
            }
            
            // 적은 더 이상 아래로 내려와서 사라지지 않음
            // 플레이어와의 직접 충돌은 총알을 통해서만 발생
        }
    }
    
    private int CalculateEnemyHorizontalMovement(Enemy enemy)
    {
        int horizontalMove = 0;
        
        // 플레이어 추적을 더 적극적으로 만들기 (수평 이동만)
        var playerCenter = _gameState.Player.Position.X + 1;
        var enemyCenter = enemy.Position.X + enemy.Width / 2;
        var distanceToPlayer = Math.Abs(playerCenter - enemyCenter);
        var playerDirection = playerCenter > enemyCenter ? 1 : -1;
        
        // 모든 적이 최소한의 움직임을 보장
        var baseMovement = Math.Max(2, (int)enemy.HorizontalSpeed);
        
        switch (enemy.MovementPattern)
        {
            case EnemyMovementPattern.Straight:
                // 직진 - 플레이어를 더 적극적으로 추적
                if (distanceToPlayer > 8)
                {
                    // 플레이어에게서 멀리 떨어져 있으면 추적
                    horizontalMove = baseMovement * playerDirection;
                }
                else if (_random.Next(0, 60) < 5) // 더 자주 방향 변경
                {
                    enemy.Direction *= -1;
                }
                if (horizontalMove == 0)
                {
                    horizontalMove = baseMovement * enemy.Direction;
                }
                break;
                
            case EnemyMovementPattern.Zigzag:
                // 지그재그 - 더 빠른 방향 전환과 플레이어 추적
                if (distanceToPlayer > 5)
                {
                    horizontalMove = baseMovement * playerDirection;
                }
                else
                {
                    if (enemy.MovementCounter % 8 == 0) // 더 빠른 지그재그
                    {
                        enemy.Direction *= -1;
                    }
                    horizontalMove = (int)(baseMovement * enemy.Direction * 1.3f);
                }
                break;
                
            case EnemyMovementPattern.Sine:
                // 사인파 패턴 - 더 큰 진폭과 플레이어 추적 혼합
                var sineValue = Math.Sin(enemy.MovementCounter * 0.2) * baseMovement * 1.5;
                var trackingComponent = baseMovement * playerDirection * 0.3f;
                horizontalMove = (int)(sineValue + trackingComponent);
                break;
        }
        
        // 최소 움직임 보장
        if (horizontalMove == 0)
        {
            horizontalMove = baseMovement * enemy.Direction;
        }
        
        return enemy.Position.X + horizontalMove;
    }

    private void CheckCollisions()
    {
        // 플레이어 총알과 적 충돌
        for (int i = _gameState.Bullets.Count - 1; i >= 0; i--)
        {
            var bullet = _gameState.Bullets[i];
            
            if (bullet.IsPlayerBullet)
            {
                for (int j = _gameState.Enemies.Count - 1; j >= 0; j--)
                {
                    var enemy = _gameState.Enemies[j];
                    
                    // 간단한 충돌 감지 - 총알이 적의 범위 안에 있는지
                    if (bullet.Position.X >= enemy.Position.X && 
                        bullet.Position.X < enemy.Position.X + enemy.Width &&
                        bullet.Position.Y >= enemy.Position.Y && 
                        bullet.Position.Y < enemy.Position.Y + enemy.Height)
                    {
                        enemy.Health--;
                        enemy.Color = GetEnemyColorByHealth(enemy.Health);
                        _gameState.Bullets.RemoveAt(i);
                        
                        if (enemy.Health <= 0)
                        {
                            _gameState.Player.Score += enemy.Points;
                            _gameState.Enemies.RemoveAt(j);
                        }
                        break;
                    }
                }
            }
            else
            {
                // 적 총알과 플레이어 충돌
                if (bullet.Position.X >= _gameState.Player.Position.X && 
                    bullet.Position.X < _gameState.Player.Position.X + _gameState.Player.Width &&
                    bullet.Position.Y >= _gameState.Player.Position.Y && 
                    bullet.Position.Y < _gameState.Player.Position.Y + _gameState.Player.Height)
                {
                    _gameState.Player.Health -= 1; // 10에서 1로 변경 (5번 맞으면 죽음)
                    _gameState.Bullets.RemoveAt(i);
                    
                    // Health가 0 이하가 되면 즉시 게임 오버
                    if (_gameState.Player.Health <= 0)
                    {
                        _gameState.GameOver = true;
                    }
                }
            }
        }

        if (_gameState.Player.Health <= 0)
            _gameState.GameOver = true;
    }

    private void SpawnEnemies()
    {
        var now = DateTime.Now;
        var spawnDelay = TimeSpan.FromMilliseconds(2000 - (_difficulty * 300));
        
        if (now - _lastEnemySpawn > spawnDelay && _gameState.Enemies.Count < 8) // 적 수 대폭 감소
        {
            var x = _random.Next(1, _gameState.ScreenWidth - 4); // 최대 적 크기 고려
            var y = _random.Next(1, _gameState.ScreenHeight - 10); // 화면 전체 높이에서 랜덤 스폰
            var health = _random.Next(1, _difficulty + 1);
            _gameState.Enemies.Add(new Enemy(new Position(x, y), health));
            _lastEnemySpawn = now;
        }
    }

    private void SpawnInitialEnemies()
    {
        // 초기 적 수를 대폭 줄여서 게임 밸런스 개선
        int initialEnemyCount = _difficulty + 2; // Easy: 3개, Normal: 4개, Hard: 5개
        for (int i = 0; i < initialEnemyCount; i++)
        {
            var x = _random.Next(1, _gameState.ScreenWidth - 4); // 최대 적 크기 고려
            var y = _random.Next(1, _gameState.ScreenHeight / 2); // 상단 절반에만 스폰
            var health = _random.Next(1, _difficulty + 1);
            _gameState.Enemies.Add(new Enemy(new Position(x, y), health));
        }
    }

    private void CheckWinCondition()
    {
        // 더 큰 화면과 더 많은 적에 맞게 승리 점수 증가
        if (_gameState.Player.Score >= 2000 * _difficulty)
        {
            _gameState.Victory = true;
        }
    }

    private void RenderGame()
    {
        try
        {
            Console.SetCursorPosition(0, 0);
            
            var buffer = new char[_gameState.ScreenWidth, _gameState.ScreenHeight];
            var colorBuffer = new ConsoleColor[_gameState.ScreenWidth, _gameState.ScreenHeight];
            
            for (int x = 0; x < _gameState.ScreenWidth; x++)
            {
                for (int y = 0; y < _gameState.ScreenHeight; y++)
                {
                    buffer[x, y] = ' ';
                    colorBuffer[x, y] = ConsoleColor.Black;
                }
            }

        foreach (var enemy in _gameState.Enemies)
        {
            if (enemy.Position.X >= 0 && enemy.Position.X + enemy.Shape.Length <= _gameState.ScreenWidth && 
                enemy.Position.Y >= 0 && enemy.Position.Y < _gameState.ScreenHeight)
            {
                // 적의 Shape에 따라 렌더링
                for (int i = 0; i < enemy.Shape.Length; i++)
                {
                    var x = enemy.Position.X + i;
                    var y = enemy.Position.Y;
                    if (x >= 0 && x < _gameState.ScreenWidth && y >= 0 && y < _gameState.ScreenHeight)
                    {
                        buffer[x, y] = enemy.Shape[i];
                        colorBuffer[x, y] = enemy.Color;
                    }
                }
            }
        }

        foreach (var bullet in _gameState.Bullets)
        {
            if (bullet.Position.X >= 0 && bullet.Position.X < _gameState.ScreenWidth && 
                bullet.Position.Y >= 0 && bullet.Position.Y < _gameState.ScreenHeight)
            {
                buffer[bullet.Position.X, bullet.Position.Y] = bullet.IsPlayerBullet ? '|' : '·';
                colorBuffer[bullet.Position.X, bullet.Position.Y] = bullet.Color;
            }
        }

        if (_gameState.Player.Position.X >= 0 && _gameState.Player.Position.X + 2 < _gameState.ScreenWidth && 
            _gameState.Player.Position.Y >= 0 && _gameState.Player.Position.Y < _gameState.ScreenHeight)
        {
            buffer[_gameState.Player.Position.X, _gameState.Player.Position.Y] = '◄';
            buffer[_gameState.Player.Position.X + 1, _gameState.Player.Position.Y] = '█';
            buffer[_gameState.Player.Position.X + 2, _gameState.Player.Position.Y] = '►';
            colorBuffer[_gameState.Player.Position.X, _gameState.Player.Position.Y] = _gameState.Player.Color;
            colorBuffer[_gameState.Player.Position.X + 1, _gameState.Player.Position.Y] = _gameState.Player.Color;
            colorBuffer[_gameState.Player.Position.X + 2, _gameState.Player.Position.Y] = _gameState.Player.Color;
        }

        for (int y = 0; y < _gameState.ScreenHeight; y++)
        {
            for (int x = 0; x < _gameState.ScreenWidth; x++)
            {
                Console.ForegroundColor = colorBuffer[x, y];
                Console.Write(buffer[x, y]);
            }
            Console.WriteLine();
        }

            Console.ForegroundColor = ConsoleColor.White;
            var healthDisplay = string.Join("", Enumerable.Repeat("♥", Math.Max(0, _gameState.Player.Health)));
            var lostHealthDisplay = string.Join("", Enumerable.Repeat("♡", Math.Max(0, 5 - _gameState.Player.Health)));
            Console.WriteLine($"Score: {_gameState.Player.Score} | Health: {healthDisplay}{lostHealthDisplay} ({_gameState.Player.Health}/5) | Level: {_gameState.Level} | AI: {(_aiMode ? "ON" : "OFF")}");
            Console.WriteLine("Controls: ← → Move, [SPACE] Fire, [A] Toggle AI, [Q] Quit");
        }
        catch (Exception ex)
        {
            // 렌더링 오류 시 게임 종료
            Console.Clear();
            Console.WriteLine($"Rendering Error: {ex.Message}");
            _gameState.GameOver = true;
        }
    }

    private void ShowStatusMessage(string message)
    {
        try
        {
            Console.SetCursorPosition(0, _gameState.ScreenHeight + 3);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Status: {message}".PadRight(Math.Min(Console.WindowWidth, 80)));
            Console.ForegroundColor = ConsoleColor.White;
        }
        catch
        {
            // StatusMessage 오류는 무시
        }
    }

    private void ShowGameOverScreen()
    {
        Console.Clear();
        Console.ForegroundColor = _gameState.Victory ? ConsoleColor.Green : ConsoleColor.Red;
        
        if (_gameState.Victory)
        {
            Console.WriteLine(@"
██╗   ██╗██╗ ██████╗████████╗ ██████╗ ██████╗ ██╗   ██╗██╗
██║   ██║██║██╔════╝╚══██╔══╝██╔═══██╗██╔══██╗╚██╗ ██╔╝██║
██║   ██║██║██║        ██║   ██║   ██║██████╔╝ ╚████╔╝ ██║
╚██╗ ██╔╝██║██║        ██║   ██║   ██║██╔══██╗  ╚██╔╝  ╚═╝
 ╚████╔╝ ██║╚██████╗   ██║   ╚██████╔╝██║  ██║   ██║   ██╗
  ╚═══╝  ╚═╝ ╚═════╝   ╚═╝    ╚═════╝ ╚═╝  ╚═╝   ╚═╝   ╚═╝
");
        }
        else
        {
            Console.WriteLine(@"
 ██████╗  ██████╗ ███╗   ███╗███████╗     ██████╗ ██╗   ██╗███████╗██████╗ 
██╔════╝ ██╔═══██╗████╗ ████║██╔════╝    ██╔═══██╗██║   ██║██╔════╝██╔══██╗
██║  ███╗██║   ██║██╔████╔██║█████╗      ██║   ██║██║   ██║█████╗  ██████╔╝
██║   ██║██║   ██║██║╚██╔╝██║██╔══╝      ██║   ██║╚██╗ ██╔╝██╔══╝  ██╔══██╗
╚██████╔╝╚██████╔╝██║ ╚═╝ ██║███████╗    ╚██████╔╝ ╚████╔╝ ███████╗██║  ██║
 ╚═════╝  ╚═════╝ ╚═╝     ╚═╝╚══════╝     ╚═════╝   ╚═══╝  ╚══════╝╚═╝  ╚═╝
");
        }
        
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"\nFinal Score: {_gameState.Player.Score}");
        Console.WriteLine($"Difficulty: {_difficulty}");
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }

    private static ConsoleColor GetEnemyColorByHealth(int health)
    {
        return health switch
        {
            3 => ConsoleColor.Magenta,  // 3체력 - 마젠타색 (가장 강함)
            2 => ConsoleColor.Yellow,   // 2체력 - 노란색
            1 => ConsoleColor.Red,      // 1체력 - 빨간색
            0 => ConsoleColor.DarkRed,  // 죽어가는 중
            _ => ConsoleColor.Red
        };
    }
}