using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 2. 时间步长与延迟增删 ===");
RunTimeStepDemo();
RunLifecycleDemo();

static void RunTimeStepDemo()
{
    double[] renderSlices = [0.2, 0.5, 0.3];
    Console.WriteLine("\n-- 可变时间步：总计 1.0 秒 --");
    var variable = new MotionWorld();
    foreach (var delta in renderSlices)
    {
        variable.Update(delta);
        Console.WriteLine($"本帧 {delta:F1} 秒：{variable.Describe()}");
    }

    Console.WriteLine("\n-- 固定时间步：同一组渲染帧，逻辑步长 0.1 秒 --");
    var fixedWorld = new MotionWorld();
    const double fixedStep = 0.1;
    var accumulator = 0.0;
    for (var frame = 0; frame < renderSlices.Length; frame++)
    {
        accumulator += renderSlices[frame];
        var steps = 0;
        while (accumulator + 1e-9 >= fixedStep)
        {
            fixedWorld.Update(fixedStep);
            accumulator -= fixedStep;
            steps++;
        }
        Console.WriteLine($"渲染帧 {frame + 1} 执行 {steps} 次固定更新：{fixedWorld.Describe()}");
    }

    var largeStep = new MovingSkeleton { Speed = 10 };
    largeStep.Update(3.5);
    Console.WriteLine($"\n单个 3.5 秒大步长：x={largeStep.X:F1}，方向={largeStep.Direction}，边界反转={largeStep.Bounces} 次");
}

static void RunLifecycleDemo()
{
    Console.WriteLine("\n-- 更新期间增删：先记请求，遍历后结算 --");
    var world = new LifecycleWorld();
    var chest = new Chest();
    var skeleton = new DyingSkeleton();
    world.Add(chest);
    world.Add(skeleton);
    world.Commit();

    chest.Open();
    world.Remove(skeleton);
    for (var frame = 1; frame <= 3; frame++)
    {
        world.Update(0.1);
        Console.WriteLine($"第 {frame} 帧更新=[{string.Join("、", world.LastUpdated)}]；结算后={world.Describe()}");
    }
    Console.WriteLine("新宝石从下一帧才更新，死亡骷髅也不会让当前遍历跳过邻居。");
}

internal interface IMotion
{
    void Update(double deltaTime);
    string Describe();
}

internal sealed class MovingSkeleton : IMotion
{
    private bool _movingRight = true;
    public double Speed { get; init; } = 6;
    public double X { get; private set; }
    public int Bounces { get; private set; }
    public string Direction => _movingRight ? "向右" : "向左";

    public void Update(double deltaTime)
    {
        var remaining = deltaTime;
        // 消耗整段时间，允许一次更新越过多个边界，而不是只反射一次。
        while (remaining > 1e-12)
        {
            var target = _movingRight ? 10.0 : 0.0;
            var timeToEdge = Math.Abs(target - X) / Speed;
            if (remaining < timeToEdge)
            {
                X += (_movingRight ? 1 : -1) * Speed * remaining;
                remaining = 0;
            }
            else
            {
                X = target;
                remaining -= timeToEdge;
                _movingRight = !_movingRight;
                Bounces++;
            }
        }
    }

    public string Describe() => $"骷髅 x={X:F1}";
}

internal sealed class TimedStatue : IMotion
{
    private double _elapsed;
    public int Shots { get; private set; }

    public void Update(double deltaTime)
    {
        _elapsed += deltaTime;
        while (_elapsed + 1e-9 >= 0.25)
        {
            _elapsed -= 0.25;
            Shots++;
        }
    }

    public string Describe() => $"雕像累计发射={Shots}";
}

internal sealed class MotionWorld
{
    private readonly MovingSkeleton _skeleton = new();
    private readonly TimedStatue _statue = new();

    public void Update(double deltaTime)
    {
        _skeleton.Update(deltaTime);
        _statue.Update(deltaTime);
    }

    public string Describe() => $"{_skeleton.Describe()}，{_statue.Describe()}";
}

internal abstract class LifecycleEntity
{
    public bool IsDead { get; set; }
    public int UpdateCalls { get; private set; }

    public void Tick(LifecycleWorld world, double deltaTime)
    {
        UpdateCalls++;
        Update(world, deltaTime);
    }

    protected abstract void Update(LifecycleWorld world, double deltaTime);
    public abstract string Describe();
}

internal sealed class Chest : LifecycleEntity
{
    private bool _opened;
    private bool _spawned;
    public void Open() => _opened = true;

    protected override void Update(LifecycleWorld world, double deltaTime)
    {
        if (!_opened || _spawned) return;
        _spawned = true;
        world.Spawn(new Gem());
    }

    public override string Describe() => "宝箱";
}

internal sealed class DyingSkeleton : LifecycleEntity
{
    protected override void Update(LifecycleWorld world, double deltaTime) { }
    public override string Describe() => "骷髅";
}

internal sealed class Gem : LifecycleEntity
{
    protected override void Update(LifecycleWorld world, double deltaTime) { }
    public override string Describe() => $"宝石(已更新 {UpdateCalls} 帧)";
}

internal sealed class LifecycleWorld
{
    private readonly List<LifecycleEntity> _entities = [];
    private readonly List<LifecycleEntity> _pendingAdd = [];
    private readonly List<LifecycleEntity> _pendingRemove = [];
    public List<string> LastUpdated { get; } = [];

    public void Add(LifecycleEntity entity) => _pendingAdd.Add(entity);

    public void Spawn(LifecycleEntity entity) => _pendingAdd.Add(entity);

    public void Remove(LifecycleEntity entity)
    {
        entity.IsDead = true;
        _pendingRemove.Add(entity);
    }

    public void Update(double deltaTime)
    {
        LastUpdated.Clear();
        // 遍历期间集合不变，因此不会跳过元素或让迭代器失效。
        foreach (var entity in _entities)
        {
            if (entity.IsDead) continue;
            LastUpdated.Add(entity.Describe().Split('(')[0]);
            entity.Tick(this, deltaTime);
        }
        Commit();
    }

    public void Commit()
    {
        foreach (var entity in _pendingRemove) _entities.Remove(entity);
        _pendingRemove.Clear();
        foreach (var entity in _pendingAdd) _entities.Add(entity);
        _pendingAdd.Clear();
    }

    public string Describe() => string.Join("、", _entities.Select(entity => entity.Describe()));
}
