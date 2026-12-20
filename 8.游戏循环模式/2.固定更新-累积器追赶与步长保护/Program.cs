using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进二：固定更新、累积器追赶与步长保护 ===");
Console.WriteLine("阻尼弹簧参数：刚度 1000，阻尼 10，固定步长 20 ms。\n");

var uniform = RunFixed("均匀时间线 [20,20,20,20,20,20]", new[] { 20, 20, 20, 20, 20, 20 }, int.MaxValue);
var uneven = RunFixed("非均匀时间线 [5,45,10,60]", new[] { 5, 45, 10, 60 }, int.MaxValue);
Console.WriteLine($"两条 120 ms 时间线：都更新 6 次；最终状态完全相同：{SameState(uniform, uneven)}");
Console.WriteLine($"  均匀：x={uniform.State.Position:F8}，v={uniform.State.Velocity:F8}");
Console.WriteLine($"  非均匀：x={uneven.State.Position:F8}，v={uneven.State.Velocity:F8}\n");

Console.WriteLine("为什么可变步长危险：把 [5,45,10,60] 重复 8 轮，共 960 ms");
var pattern = new[] { 5, 45, 10, 60 };
var longPattern = Enumerable.Range(0, 8).SelectMany(_ => pattern).ToArray();
var fixedLong = RunFixed("固定 20 ms 更新", longPattern, int.MaxValue, printFrames: false);
var variableLong = RunVariable(longPattern);
Console.WriteLine($"  固定更新：{fixedLong.UpdateCount} 次，x={fixedLong.State.Position:E6}，v={fixedLong.State.Velocity:E6}");
Console.WriteLine($"  可变更新：{variableLong.UpdateCount} 次，x={variableLong.State.Position:E6}，v={variableLong.State.Velocity:E6}");
Console.WriteLine("  60 ms 大步长让显式积分不断放大误差；固定更新保持同样的稳定积分路径。\n");

var protectedFrame = RunFixed("单帧卡顿 150 ms，最多追赶 5 步", new[] { 150 }, maxUpdatesPerFrame: 5);
var result = protectedFrame.FrameResults.Single();
Console.WriteLine($"保护结果：更新 {result.Updates} 次，消费 100 ms，剩余 {result.LagMilliseconds} ms，丢弃 {result.DroppedMilliseconds} ms。");
Console.WriteLine("只丢弃完整的 40 ms，保留不足一步的 10 ms；避免卡顿越久、追赶越多、下一帧更卡的死亡螺旋。");

static FixedRunResult RunFixed(
    string label,
    int[] frameMilliseconds,
    int maxUpdatesPerFrame,
    bool printFrames = true)
{
    const int stepMilliseconds = 20;
    var state = new SpringState(1.0, 0.0);
    var lag = 0;
    var updateCount = 0;
    var results = new List<FrameResult>();

    if (printFrames)
    {
        Console.WriteLine(label);
    }

    foreach (var elapsed in frameMilliseconds)
    {
        lag += elapsed;
        var updates = 0;
        while (lag >= stepMilliseconds && updates < maxUpdatesPerFrame)
        {
            state = Integrate(state, stepMilliseconds / 1000.0);
            lag -= stepMilliseconds;
            updates++;
            updateCount++;
        }

        var dropped = 0;
        if (updates == maxUpdatesPerFrame && lag >= stepMilliseconds)
        {
            dropped = lag - lag % stepMilliseconds;
            lag %= stepMilliseconds;
        }

        results.Add(new FrameResult(elapsed, updates, lag, dropped));
        if (printFrames)
        {
            Console.WriteLine($"  本帧 {elapsed,3} ms：更新 {updates} 次，剩余 lag={lag,2} ms" +
                (dropped > 0 ? $"，丢弃 {dropped} ms" : string.Empty));
        }
    }

    if (printFrames)
    {
        Console.WriteLine();
    }

    return new FixedRunResult(state, updateCount, results);
}

static VariableRunResult RunVariable(int[] frameMilliseconds)
{
    var state = new SpringState(1.0, 0.0);
    foreach (var elapsed in frameMilliseconds)
    {
        state = Integrate(state, elapsed / 1000.0);
    }

    return new VariableRunResult(state, frameMilliseconds.Length);
}

static SpringState Integrate(SpringState state, double deltaSeconds)
{
    const double stiffness = 1000.0;
    const double damping = 10.0;
    var acceleration = -stiffness * state.Position - damping * state.Velocity;
    var velocity = state.Velocity + acceleration * deltaSeconds;
    var position = state.Position + velocity * deltaSeconds;
    return new SpringState(position, velocity);
}

static bool SameState(FixedRunResult first, FixedRunResult second) =>
    first.State.Equals(second.State);

internal readonly record struct SpringState(double Position, double Velocity);
internal readonly record struct FrameResult(int ElapsedMilliseconds, int Updates, int LagMilliseconds, int DroppedMilliseconds);
internal readonly record struct FixedRunResult(SpringState State, int UpdateCount, List<FrameResult> FrameResults);
internal readonly record struct VariableRunResult(SpringState State, int UpdateCount);
