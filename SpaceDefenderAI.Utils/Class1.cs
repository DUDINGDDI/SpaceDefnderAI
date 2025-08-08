namespace SpaceDefenderAI.Utils;

public static class ConsoleHelper
{
    public static void SetConsoleSize(int width, int height)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                Console.SetWindowSize(Math.Min(width, Console.LargestWindowWidth), 
                                    Math.Min(height, Console.LargestWindowHeight));
                Console.SetBufferSize(width, height);
            }
        }
        catch
        {
        }
    }

    public static void HideCursor()
    {
        Console.CursorVisible = false;
    }

    public static void ShowCursor()
    {
        Console.CursorVisible = true;
    }

    public static void SetTitle(string title)
    {
        Console.Title = title;
    }
}

public static class GameMath
{
    public static double Distance(int x1, int y1, int x2, int y2)
    {
        return Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2));
    }

    public static bool IsInRange(int value, int min, int max)
    {
        return value >= min && value <= max;
    }

    public static int Clamp(int value, int min, int max)
    {
        return Math.Max(min, Math.Min(max, value));
    }
}

public class PerformanceTracker
{
    private DateTime _lastUpdate = DateTime.Now;
    private int _frameCount = 0;
    private double _fps = 0;

    public double FPS => _fps;

    public void Update()
    {
        _frameCount++;
        var now = DateTime.Now;
        var elapsed = (now - _lastUpdate).TotalSeconds;

        if (elapsed >= 1.0)
        {
            _fps = _frameCount / elapsed;
            _frameCount = 0;
            _lastUpdate = now;
        }
    }
}
