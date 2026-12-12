using System.Diagnostics;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进三：交换引用，还是复制数据？ ===\n");
DemonstratePointerSwap();
DemonstrateCopySwap();
RunBenchmark();

static void DemonstratePointerSwap()
{
    Console.WriteLine("A. 指针/引用交换");
    var a = new[] { 0, 0 };
    var b = new[] { 0, 0 };
    var current = a;
    var next = b;
    var oldCurrent = current;
    var oldNext = next;

    for (var frame = 1; frame <= 3; frame++)
    {
        Console.WriteLine($"  第 {frame} 帧绘制前，后台旧数据：[{string.Join(", ", next)}]");
        next[0] = frame; // 故意只画第一个像素，让旧数据的去向可见。
        Swap(ref current, ref next);
        Console.WriteLine($"  第 {frame} 帧交换后，屏幕数据：[{string.Join(", ", current)}]");
    }

    Console.WriteLine($"  原来的后台对象已成为当前对象：{ReferenceEquals(oldNext, current)}");
    Console.WriteLine($"  原来的当前对象现在成为后台对象：{ReferenceEquals(oldCurrent, next)}");
    Console.WriteLine("  第 3 帧的后台带着第 1 帧数据：引用交换时，后台保存的是两轮前的数据。\n");
}

static void DemonstrateCopySwap()
{
    Console.WriteLine("B. 复制交换");
    var current = new[] { 0, 0 };
    var next = new[] { 0, 0 };

    for (var frame = 1; frame <= 3; frame++)
    {
        Console.WriteLine($"  第 {frame} 帧绘制前，后台旧数据：[{string.Join(", ", next)}]");
        next[0] = frame;
        Array.Copy(next, current, next.Length);
        Console.WriteLine($"  第 {frame} 帧复制后，屏幕数据：[{string.Join(", ", current)}]");
    }

    Console.WriteLine("  Current 始终指向同一块显示内存，Next 保留的是上一帧数据。\n");
}

static void RunBenchmark()
{
    const int pixelCount = 64 * 36;
    const int iterations = 200_000;
    var a = new int[pixelCount];
    var b = new int[pixelCount];
    Array.Fill(a, 17);
    Array.Fill(b, 29);

    // 先热身，尽量排除 JIT 对第一次计时的影响。
    MeasurePointerSwaps(a, b, 1_000);
    MeasureCopies(a, b, 1_000);

    var pointerTicks = MeasurePointerSwaps(a, b, iterations);
    var copyTicks = MeasureCopies(a, b, iterations);
    var pointerMilliseconds = pointerTicks * 1000.0 / Stopwatch.Frequency;
    var copyMilliseconds = copyTicks * 1000.0 / Stopwatch.Frequency;

    Console.WriteLine($"C. 实测：{pixelCount} 个 int 像素，两种策略各执行 {iterations:N0} 次（Release）");
    Console.WriteLine($"  引用交换：{pointerMilliseconds:F3} ms，{pointerMilliseconds * 1_000_000 / iterations:F1} ns/次");
    Console.WriteLine($"  Array.Copy：{copyMilliseconds:F3} ms，{copyMilliseconds * 1_000_000 / iterations:F1} ns/次");
    Console.WriteLine($"  两块缓冲合计：{(pixelCount * sizeof(int) * 2) / 1024.0:F0} KiB；复制还要占用内存带宽。");
    Console.WriteLine($"  校验值：{a[0]}/{b[0]}（防止只测量无效代码）");
}

static long MeasurePointerSwaps(int[] a, int[] b, int iterations)
{
    var current = a;
    var next = b;
    var stopwatch = Stopwatch.StartNew();
    for (var i = 0; i < iterations; i++)
    {
        Swap(ref current, ref next);
    }

    stopwatch.Stop();
    GC.KeepAlive(current);
    GC.KeepAlive(next);
    return stopwatch.ElapsedTicks;
}

static long MeasureCopies(int[] current, int[] next, int iterations)
{
    var stopwatch = Stopwatch.StartNew();
    for (var i = 0; i < iterations; i++)
    {
        Array.Copy(next, current, next.Length);
    }

    stopwatch.Stop();
    GC.KeepAlive(current);
    return stopwatch.ElapsedTicks;
}

static void Swap<T>(ref T first, ref T second) => (first, second) = (second, first);
