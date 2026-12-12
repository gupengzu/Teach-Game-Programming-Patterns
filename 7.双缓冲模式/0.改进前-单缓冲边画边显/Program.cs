using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进前：只有一个帧缓冲，边画边显示 ===");
Console.WriteLine("六个字符代表一帧；扫描发生在绘制 2、4、6 个字符之后。\n");

var screen = new SingleFrameBuffer();
var frames = new[]
{
    "眉眉眼眼嘴嘴".ToCharArray(),
    "星星爱爱心心".ToCharArray()
};

var halfFrameCount = 0;
for (var frame = 0; frame < frames.Length; frame++)
{
    Console.WriteLine($"第 {frame + 1} 帧，目标画面：{new string(frames[frame])}");
    for (var pixel = 0; pixel < frames[frame].Length; pixel++)
    {
        screen.Draw(pixel, frames[frame][pixel]);

        // 用确定的读取点模拟显示扫描与绘制同时进行，不需要真的创建线程。
        if ((pixel + 1) % 2 == 0)
        {
            var visible = screen.Read();
            var complete = visible == new string(frames[frame]);
            if (!complete)
            {
                halfFrameCount++;
            }

            Console.WriteLine($"  已绘制 {pixel + 1}/6，屏幕读取：{visible}  {(complete ? "完整帧" : "半帧")}");
        }
    }

    Console.WriteLine();
}

Console.WriteLine($"六次读取中出现 {halfFrameCount} 次半帧：新内容、旧内容和空白被混在同一画面里。");

internal sealed class SingleFrameBuffer
{
    private readonly char[] _pixels = "······".ToCharArray();

    public void Draw(int index, char pixel) => _pixels[index] = pixel;

    public string Read() => new(_pixels);
}
