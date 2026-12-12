using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进一：后台绘制，完成后交换 ===\n");

var buffers = new DoubleFrameBuffer();
var frames = new[]
{
    "眉眉眼眼嘴嘴".ToCharArray(),
    "星星爱爱心心".ToCharArray()
};

var screenReads = 0;
var incompleteDrawReads = 0;
for (var frame = 0; frame < frames.Length; frame++)
{
    buffers.BeginDraw();
    Console.WriteLine($"第 {frame + 1} 帧，目标画面：{new string(frames[frame])}");
    Console.WriteLine($"  绘制前：当前={buffers.Current.Name}，后台={buffers.Next.Name}");

    for (var pixel = 0; pixel < frames[frame].Length; pixel++)
    {
        buffers.Draw(pixel, frames[frame][pixel]);
        if ((pixel + 1) % 2 == 0)
        {
            // 显示端只读 Current，因此后台画成什么样都不会泄漏出去。
            var visible = buffers.ReadVisible();
            screenReads++;
            if (pixel + 1 < frames[frame].Length)
            {
                incompleteDrawReads++;
            }

            Console.WriteLine($"  后台已画 {pixel + 1}/6：屏幕={visible}，后台={buffers.ReadNext()}");
        }
    }

    buffers.Swap();
    Console.WriteLine($"  交换后：当前={buffers.Current.Name}，后台={buffers.Next.Name}，屏幕={buffers.ReadVisible()}\n");
}

Console.WriteLine($"绘制期间共读取屏幕 {screenReads} 次，其中 {incompleteDrawReads} 次后台尚未画完；泄漏到屏幕的半帧数：0。");
Console.WriteLine("代价：两个 6 像素缓冲，共 12 像素，像素内存是单缓冲的 2 倍；每帧只在交换点同步一次。");

internal sealed class FrameBuffer
{
    private readonly char[] _pixels = "······".ToCharArray();

    public FrameBuffer(string name) => Name = name;

    public string Name { get; }

    public void Clear()
    {
        Array.Fill(_pixels, '·');
    }

    public void Draw(int index, char pixel) => _pixels[index] = pixel;

    public string Read() => new(_pixels);
}

internal sealed class DoubleFrameBuffer
{
    public DoubleFrameBuffer()
    {
        Current = new FrameBuffer("A");
        Next = new FrameBuffer("B");
    }

    public FrameBuffer Current { get; private set; }

    public FrameBuffer Next { get; private set; }

    public void BeginDraw() => Next.Clear();

    public void Draw(int index, char pixel) => Next.Draw(index, pixel);

    public string ReadVisible() => Current.Read();

    public string ReadNext() => Next.Read();

    public void Swap() => (Current, Next) = (Next, Current);
}
