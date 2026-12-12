using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 改进二：角色状态也使用双缓冲 ===");
Console.WriteLine("规则：哈利总会扇巴迪；巴迪、查普只有在本帧已被扇时，才扇下一个人。\n");

var forward = new[] { 0, 1, 2 };
var reverse = new[] { 2, 1, 0 };

Console.WriteLine("单缓冲：更新顺序会改变同一帧的结果");
var singleForward = RunSingleBuffered(forward);
var singleReverse = RunSingleBuffered(reverse);
PrintFrames("正序：哈利 → 巴迪 → 查普", singleForward);
PrintFrames("反序：查普 → 巴迪 → 哈利", singleReverse);

Console.WriteLine("双缓冲：所有人读 Current、写 Next，最后统一交换");
var doubleForward = RunDoubleBuffered(forward);
var doubleReverse = RunDoubleBuffered(reverse);
PrintFrames("正序：哈利 → 巴迪 → 查普", doubleForward);
PrintFrames("反序：查普 → 巴迪 → 哈利", doubleReverse);

Console.WriteLine($"单缓冲正反顺序三帧完全一致：{singleForward.SequenceEqual(singleReverse)}");
Console.WriteLine($"双缓冲正反顺序三帧完全一致：{doubleForward.SequenceEqual(doubleReverse)}");
Console.WriteLine("关键不是把交换藏进每个角色，而是让整个场景在同一时刻交换。");

static List<string> RunSingleBuffered(int[] order)
{
    var actors = new[]
    {
        new SingleActor("哈利"),
        new SingleActor("巴迪"),
        new SingleActor("查普")
    };
    var frames = new List<string>();

    for (var frame = 0; frame < 3; frame++)
    {
        foreach (var actor in actors)
        {
            actor.IsSlapped = false;
        }

        foreach (var index in order)
        {
            ActOnSingleBuffer(actors, index);
        }

        frames.Add(Snapshot(actors.Select(actor => actor.IsSlapped).ToArray()));
    }

    return frames;
}

static void ActOnSingleBuffer(SingleActor[] actors, int self)
{
    if (self == 0 || actors[self].IsSlapped)
    {
        actors[(self + 1) % actors.Length].IsSlapped = true;
    }
}

static List<string> RunDoubleBuffered(int[] order)
{
    var scene = new DoubleBufferedScene("哈利", "巴迪", "查普");
    var frames = new List<string>();

    for (var frame = 0; frame < 3; frame++)
    {
        scene.Update(order);
        frames.Add(scene.Snapshot());
    }

    return frames;
}

static void PrintFrames(string title, IEnumerable<string> frames)
{
    Console.WriteLine($"  {title}");
    var frameNumber = 1;
    foreach (var frame in frames)
    {
        Console.WriteLine($"    第 {frameNumber++} 帧：{frame}");
    }
}

static string Snapshot(bool[] states)
{
    var names = new[] { "哈利", "巴迪", "查普" };
    return string.Join("，", states.Select((state, index) => $"{names[index]}={(state ? "被扇" : "没被扇")}"));
}

internal sealed class SingleActor
{
    public SingleActor(string name) => Name = name;

    public string Name { get; }

    public bool IsSlapped { get; set; }
}

internal readonly record struct ActorState(string Name, bool IsSlapped);

internal sealed class DoubleBufferedScene
{
    private ActorState[] _current;
    private ActorState[] _next;

    public DoubleBufferedScene(params string[] names)
    {
        _current = names.Select(name => new ActorState(name, false)).ToArray();
        _next = (ActorState[])_current.Clone();
    }

    public void Update(int[] order)
    {
        // 只清空下一份状态，Current 在整个更新期间保持不变。
        for (var i = 0; i < _next.Length; i++)
        {
            _next[i] = new ActorState(_current[i].Name, false);
        }

        foreach (var self in order)
        {
            Act(self);
        }

        Swap();
    }

    private void Act(int self)
    {
        // 所有判断都读 Current；所有修改都只写 Next。
        if (self == 0 || _current[self].IsSlapped)
        {
            var target = (self + 1) % _next.Length;
            _next[target] = _next[target] with { IsSlapped = true };
        }
    }

    private void Swap() => (_current, _next) = (_next, _current);

    public string Snapshot() => string.Join("，", _current.Select(actor =>
        $"{actor.Name}={(actor.IsSlapped ? "被扇" : "没被扇")}"));
}
