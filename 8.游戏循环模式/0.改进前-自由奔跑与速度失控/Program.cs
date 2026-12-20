using System.Diagnostics;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进前：自由奔跑，每帧固定移动 ===");
Console.WriteLine("输入来自脚本，不调用 ReadKey，也不依赖交互式控制台。\n");

var light = Run("轻工作量", workloadMilliseconds: 2);
var heavy = Run("重工作量", workloadMilliseconds: 20);

Console.WriteLine("对比：");
PrintResult(light);
PrintResult(heavy);
Console.WriteLine($"相同 12 帧里怪物都走了 6 米，但现实速度相差 {light.MonsterMetersPerSecond / heavy.MonsterMetersPerSecond:F2} 倍。");
Console.WriteLine("问题：Update 没接收经过时间，机器越快，游戏越快；负载越重，游戏越慢。");

static LoopResult Run(string label, int workloadMilliseconds)
{
    const int frameCount = 12;
    const double metersPerFrame = 0.5;
    var monsterPosition = 0.0;
    var stopwatch = Stopwatch.StartNew();

    for (var frame = 1; frame <= frameCount; frame++)
    {
        ProcessScriptedInput(frame);

        // 错误示范：游戏速度绑定帧数，而不是真实经过时间。
        monsterPosition += metersPerFrame;

        // 用有限休眠模拟本帧 AI、物理与渲染的工作量。
        Thread.Sleep(workloadMilliseconds);
    }

    stopwatch.Stop();
    var elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
    return new LoopResult(label, frameCount, stopwatch.Elapsed.TotalMilliseconds,
        frameCount / elapsedSeconds, monsterPosition, monsterPosition / elapsedSeconds);
}

static void ProcessScriptedInput(int frame)
{
    // 非阻塞输入：只处理这一帧已经到达的事件，没有事件就立即继续。
    if (frame == 1)
    {
        Console.WriteLine("  第 1 帧输入：玩家开始向右移动");
    }
    else if (frame == 7)
    {
        Console.WriteLine("  第 7 帧输入：玩家停止移动");
    }
}

static void PrintResult(LoopResult result)
{
    Console.WriteLine($"  {result.Label}：{result.Frames} 帧耗时 {result.ElapsedMilliseconds:F1} ms，" +
        $"平均 {result.Fps:F1} FPS；怪物 {result.MonsterPosition:F1} 米，{result.MonsterMetersPerSecond:F1} 米/秒");
}

internal readonly record struct LoopResult(
    string Label,
    int Frames,
    double ElapsedMilliseconds,
    double Fps,
    double MonsterPosition,
    double MonsterMetersPerSecond);
