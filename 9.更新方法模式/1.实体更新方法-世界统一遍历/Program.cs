using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 1. 实体更新方法：世界统一遍历 ===");
var world = new World();
world.Add(new Skeleton());
world.Add(new Statue("左雕像", 3));
world.Add(new Statue("右雕像", 2));

for (var frame = 1; frame <= 6; frame++)
{
    Console.WriteLine($"\n第 {frame} 帧：处理女武神输入");
    world.UpdateAll();
    world.Render();
}

Console.WriteLine("新增实体只需 Add：世界统一调度 3 个实体，各自保存行为状态。");

internal abstract class Entity
{
    protected Entity(string name) => Name = name;
    public string Name { get; }

    // 每次调用只推进一帧，实体自己保存跨帧所需的状态。
    public abstract void Update();
    public abstract string Describe();
}

internal sealed class Skeleton : Entity
{
    private bool _patrollingLeft;
    public Skeleton() : base("骷髅") { }
    public double X { get; private set; }

    public override void Update()
    {
        if (_patrollingLeft)
        {
            X--;
            if (X <= 0) _patrollingLeft = false;
        }
        else
        {
            X++;
            if (X >= 3) _patrollingLeft = true;
        }
    }

    public override string Describe() => $"{Name} x={X}";
}

internal sealed class Statue : Entity
{
    private readonly int _delay;
    private int _frames;
    private bool _fired;

    public Statue(string name, int delay) : base(name) => _delay = delay;

    public override void Update()
    {
        _fired = false;
        _frames++;
        if (_frames != _delay) return;
        _frames = 0;
        _fired = true;
    }

    public override string Describe() =>
        _fired ? $"{Name} 发射闪电" : $"{Name} 蓄力 {_frames}/{_delay}";
}

internal sealed class World
{
    private readonly List<Entity> _entities = [];
    public void Add(Entity entity) => _entities.Add(entity);

    public void UpdateAll()
    {
        foreach (var entity in _entities) entity.Update();
    }

    public void Render() =>
        Console.WriteLine("渲染：" + string.Join(" | ", _entities.Select(entity => entity.Describe())));
}
