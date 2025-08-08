namespace SpaceDefenderAI.GameEngine;

public record Position(int X, int Y);

public class GameObject
{
    public Position Position { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public ConsoleColor Color { get; set; }
    public bool IsActive { get; set; } = true;
    
    public GameObject(Position position, int width = 1, int height = 1, ConsoleColor color = ConsoleColor.White)
    {
        Position = position;
        Width = width;
        Height = height;
        Color = color;
    }
    
    public bool CollidesWith(GameObject other)
    {
        return Position.X < other.Position.X + other.Width &&
               Position.X + Width > other.Position.X &&
               Position.Y < other.Position.Y + other.Height &&
               Position.Y + Height > other.Position.Y;
    }
}

public class Player : GameObject
{
    public int Health { get; set; }
    public int Score { get; set; }
    public DateTime LastShot { get; set; }
    
    public Player(Position position) : base(position, 3, 2, ConsoleColor.Green)
    {
        Health = 5; // 5번 맞으면 죽도록 변경
        Score = 0;
    }
    
    public bool CanShoot => DateTime.Now - LastShot > TimeSpan.FromMilliseconds(200);
}

public class Enemy : GameObject
{
    public int Health { get; set; }
    public int Points { get; set; }
    public float Speed { get; set; }
    public float HorizontalSpeed { get; set; }
    public int Direction { get; set; } // -1 = 왼쪽, 1 = 오른쪽
    public EnemyMovementPattern MovementPattern { get; set; }
    public int MovementCounter { get; set; } // 움직임 패턴용 카운터
    public string Shape { get; set; }
    
    public Enemy(Position position, int health = 1) : base(position, 3, 1, GetEnemyColor(health))
    {
        Health = health;
        Points = health * 10;
        Speed = 1.0f + (health * 0.2f);
        HorizontalSpeed = 1.5f + (health * 0.5f); // 더 빠른 수평 이동
        Direction = Random.Shared.Next(0, 2) == 0 ? -1 : 1; // 랜덤 방향
        MovementPattern = (EnemyMovementPattern)Random.Shared.Next(0, 3);
        MovementCounter = 0;
        Shape = GetEnemyShape(health);
        Width = Shape.Length; // Shape 길이에 맞게 Width 업데이트
    }
    
    private static ConsoleColor GetEnemyColor(int health)
    {
        return health switch
        {
            1 => ConsoleColor.Red,      // 1체력 - 빨간색
            2 => ConsoleColor.Yellow,   // 2체력 - 노란색  
            3 => ConsoleColor.Magenta,  // 3체력 - 마젠타색
            _ => ConsoleColor.Red
        };
    }
    
    private static string GetEnemyShape(int health)
    {
        var shapes = health switch
        {
            1 => new[] { "><", "oo", "<<", ">>" },  // 1체력 - 작은 적들
            2 => new[] { "/O\\", "\\O/", "^O^" },    // 2체력 - 중간 적들
            3 => new[] { "/M\\", "\\W/", "<X>" },    // 3체력 - 강한 적들
            _ => new[] { "><" }
        };
        return shapes[Random.Shared.Next(shapes.Length)];
    }
}

public class Bullet : GameObject
{
    public bool IsPlayerBullet { get; set; }
    public float Speed { get; set; }
    
    public Bullet(Position position, bool isPlayerBullet = true) : base(position, 1, 1, isPlayerBullet ? ConsoleColor.Yellow : ConsoleColor.Magenta)
    {
        IsPlayerBullet = isPlayerBullet;
        Speed = isPlayerBullet ? 2.0f : 1.0f;
    }
}

public enum GameAction
{
    None,
    MoveLeft,
    MoveRight,
    Fire,
    Quit
}

public enum EnemyMovementPattern
{
    Straight,    // 직진
    Zigzag,      // 지그재그
    Sine         // 사인파 패턴
}

public class GameState
{
    public Player Player { get; set; }
    public List<Enemy> Enemies { get; set; } = new();
    public List<Bullet> Bullets { get; set; } = new();
    public int Level { get; set; } = 1;
    public bool GameOver { get; set; }
    public bool Victory { get; set; }
    public int ScreenWidth { get; set; } = 120;
    public int ScreenHeight { get; set; } = 40;
    
    public GameState()
    {
        Player = new Player(new Position(60, 35)); // 중앙 하단 위치
    }
}
