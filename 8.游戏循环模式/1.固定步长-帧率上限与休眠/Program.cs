using System.Diagnostics;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进一：固定 1/60 秒更新，并用休眠限制帧率上限 ===");
Console.WriteLine("共 12 帧：前 9 帧工作量较轻，后 3 帧故意超过 16.667 ms 预算。\n");

const int frameCount = 12;
const int updatesPerSecond = 60;
const double fixedDeltaSeconds = 1.0 / updatesPerSecond;
const double speedMetersPerSecond = 3.0;
var targetFrameTime = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / updatesPerSecond);
var position = 0.0;
var updateCount = 0;
var totalSleep = TimeSpan.Zero;
var total = Stopwatch.StartNew();

for (var frame = 1; frame <= frameCount; frame++)
{
    var frameStart = total.Elapsed;

    // 每次更新都拿到同一个 dt，游戏速度不再随帧率改变。
    position += speedMetersPerSecond * fixedDeltaSeconds;
    updateCount++;

    var workloadMilliseconds = frame <= 9 ? 2 : 25;
    var work = Stopwatch.StartNew();
    Thread.Sleep(workloadMilliseconds);
    work.Stop();

    var sleep = TimeSpan.Zero;
    var remaining = targetFrameTime - (total.Elapsed - frameStart);
    if (remaining > TimeSpan.Zero)
    {
        var sleepWatch = Stopwatch.StartNew();
        Thread.Sleep(remaining);
        sleepWatch.Stop();
        sleep = sleepWatch.Elapsed;
        totalSleep += sleep;
    }

    var frameEnd = total.Elapsed;
    var frameDuration = frameEnd - frameStart;

    Console.WriteLine($"第 {frame,2} 帧：工作 {work.Elapsed.TotalMilliseconds,5:F1} ms，" +
        $"休眠 {sleep.TotalMilliseconds,5:F1} ms，本帧 {frameDuration.TotalMilliseconds,5:F1} ms，位置 {position:F2} m");
}

total.Stop();
var elapsedSeconds = total.Elapsed.TotalSeconds;
Console.WriteLine($"\n实测总耗时：{total.Elapsed.TotalMilliseconds:F1} ms，平均帧率：{frameCount / elapsedSeconds:F1} FPS");
Console.WriteLine($"固定更新 {updateCount} 次，每次 {fixedDeltaSeconds:F6} 秒，位置：{position:F2} m");
Console.WriteLine($"累计休眠：{totalSleep.TotalMilliseconds:F1} ms；后 3 帧超预算，因此无休眠且无法维持 60 FPS。");
Console.WriteLine($"目标帧间隔：{targetFrameTime.TotalMilliseconds:F3} ms。Sleep 只保证至少睡这么久，实际间隔会受系统调度影响。");
Console.WriteLine("仍未解决：超预算时没有追赶更新，现实时间与游戏时间会再次脱节。");
