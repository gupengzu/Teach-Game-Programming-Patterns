using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进三：固定 20 ms 更新，10 ms 渲染一次，并用 lag 插值 ===\n");

const int stepMilliseconds = 20;
const double speed = 100.0;
var lag = 0;
var updates = 0;
var previous = 0.0;
var current = 0.0;

for (var render = 1; render <= 6; render++)
{
    const int elapsedMilliseconds = 10;
    lag += elapsedMilliseconds;

    var updatesThisFrame = 0;
    while (lag >= stepMilliseconds)
    {
        previous = current;
        current += speed * (stepMilliseconds / 1000.0);
        lag -= stepMilliseconds;
        updates++;
        updatesThisFrame++;
    }

    var alpha = (double)lag / stepMilliseconds;
    var displayed = previous + (current - previous) * alpha;
    Console.WriteLine($"渲染 {render}：物理更新 {updatesThisFrame} 次，lag={lag,2} ms，alpha={alpha:F1}，" +
        $"previous={previous:F1}，current={current:F1}，显示 x={displayed:F1}");
}

Console.WriteLine($"\n结果：6 次渲染只执行 {updates} 次物理更新；画面位置连续，物理仍严格按 20 ms 前进。");
Console.WriteLine($"插值有延迟：物理已到 x={current:F1}，最后一次显示 x={previous:F1}，相差一个固定步长。");

Console.WriteLine("\n外推可以减少等待，但可能猜错：");
var physicalPosition = 8.0;
var wallPosition = 10.0;
var extrapolationSeconds = 0.020;
var extrapolated = physicalPosition + 120.0 * extrapolationSeconds;
Console.WriteLine($"  物理位置 x={physicalPosition:F2}，墙在 x={wallPosition:F2}，向前猜 20 ms：x={extrapolated:F2}");
Console.WriteLine($"  视觉上越过墙面 {Math.Max(0, extrapolated - wallPosition):F2} 米；物理位置仍是 {physicalPosition:F2}。 ");
Console.WriteLine("  插值/外推只用于渲染，绝不能把猜测位置写回物理状态，否则碰撞与回放都会被污染。");
