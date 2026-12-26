using System.Diagnostics;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 3. 活动集合：休眠对象与性能 ===");
RunGameDemo();
RunBenchmark();

static void RunGameDemo()
{
    var world = new World();
    var skeleton = new ActiveSkeleton();
    var left = new ActiveStatue("左雕像");
    var right = new ActiveStatue("右雕像");
    world.Add(skeleton);
    world.Add(left);
    world.Add(right);
    world.SetActive(right, false);

    for (var frame = 1; frame <= 5; frame++)
    {
        if (frame == 4)
        {
            world.SetActive(right, true);
            Console.WriteLine("\n唤醒右雕像：下一帧重新加入活动集合。");
        }

        world.Update(0.1);
        Console.WriteLine($"第 {frame} 帧：活动={world.ActiveCount}，更新={world.ActiveVisitsThisFrame} 次 | " +
                          $"骷髅 x={skeleton.X:F1}，左像发射={left.Shots}，右像发射={right.Shots}");
    }

    Console.WriteLine($"更新调用：骷髅={skeleton.UpdateCalls}，左雕像={left.UpdateCalls}，右雕像={right.UpdateCalls}");
    Console.WriteLine($"活动集合实际遍历={world.ActiveVisits} 次；若扫描全量列表则检查={5 * 3} 个槽位。");
}

static void RunBenchmark()
{
    const int entityCount = 10_000;
    const int activeCount = 1_000;
    const int frames = 2_000;
    var all = Enumerable.Range(0, entityCount)
        .Select(index => new BenchEntity { IsActive = index < activeCount })
        .ToArray();
    var active = all.Where(entity => entity.IsActive).ToList();

    // 先热身，减少 JIT 对第一轮计时的影响。
    ScanAll(all, 10, out _);
    ScanActive(active, 10, out _);
    foreach (var entity in all) entity.Ticks = 0;

    var stopwatch = Stopwatch.StartNew();
    ScanAll(all, frames, out var allVisits);
    stopwatch.Stop();
    var allMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

    foreach (var entity in all) entity.Ticks = 0;
    stopwatch.Restart();
    ScanActive(active, frames, out var activeVisits);
    stopwatch.Stop();
    var activeMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
    var checksum = all.Sum(entity => entity.Ticks);

    Console.WriteLine("\n-- 本机微基准（Release，已热身；仅比较这两种遍历） --");
    Console.WriteLine($"实体={entityCount:N0}，活动={activeCount:N0}，休眠={entityCount - activeCount:N0}，帧数={frames:N0}");
    Console.WriteLine($"全量扫描：{allMilliseconds:F2} ms，实际检查={allVisits:N0} 次");
    Console.WriteLine($"活动集合：{activeMilliseconds:F2} ms，实际访问={activeVisits:N0} 次");
    Console.WriteLine($"防止计算被优化的校验值={checksum:N0}；耗时随机器与负载变化。 ");
}

static void ScanAll(IEnumerable<BenchEntity> all, int frames, out long visits)
{
    visits = 0;
    for (var frame = 0; frame < frames; frame++)
    {
        foreach (var entity in all)
        {
            visits++;
            if (entity.IsActive) entity.Update();
        }
    }
}

static void ScanActive(List<BenchEntity> active, int frames, out long visits)
{
    visits = 0;
    for (var frame = 0; frame < frames; frame++)
    {
        for (var index = 0; index < active.Count; index++)
        {
            active[index].Update();
            visits++;
        }
    }
}

internal abstract class ActiveEntity
{
    protected ActiveEntity(string name) => Name = name;
    public string Name { get; }
    public bool IsActive { get; set; } = true;
    public int UpdateCalls { get; private set; }

    public void Tick(double deltaTime)
    {
        UpdateCalls++;
        Update(deltaTime);
    }

    protected abstract void Update(double deltaTime);
}

internal sealed class ActiveSkeleton : ActiveEntity
{
    private bool _left;
    public ActiveSkeleton() : base("骷髅") { }
    public double X { get; private set; }

    protected override void Update(double deltaTime)
    {
        X += (_left ? -1 : 1) * deltaTime;
        if (X >= 2) _left = true;
        if (X <= 0) _left = false;
    }
}

internal sealed class ActiveStatue : ActiveEntity
{
    private double _elapsed;
    public ActiveStatue(string name) : base(name) { }
    public int Shots { get; private set; }

    protected override void Update(double deltaTime)
    {
        _elapsed += deltaTime;
        while (_elapsed + 1e-9 >= 0.2)
        {
            _elapsed -= 0.2;
            Shots++;
        }
    }
}

internal sealed class World
{
    private readonly List<ActiveEntity> _entities = [];
    private readonly List<ActiveEntity> _active = [];
    private bool _activeDirty = true;

    public int ActiveCount => _active.Count;
    public int ActiveVisitsThisFrame { get; private set; }
    public long ActiveVisits { get; private set; }

    public void Add(ActiveEntity entity)
    {
        _entities.Add(entity);
        _activeDirty = true;
    }

    public void SetActive(ActiveEntity entity, bool value)
    {
        if (entity.IsActive == value) return;
        entity.IsActive = value;
        _activeDirty = true;
    }

    public void Update(double deltaTime)
    {
        if (_activeDirty) RebuildActiveList();
        ActiveVisitsThisFrame = _active.Count;
        ActiveVisits += _active.Count;

        // 若 Update 内改变活动状态，下一次遍历前统一重建集合。
        for (var index = 0; index < _active.Count; index++)
        {
            var entity = _active[index];
            if (entity.IsActive) entity.Tick(deltaTime);
        }
    }

    private void RebuildActiveList()
    {
        _active.Clear();
        foreach (var entity in _entities)
        {
            if (entity.IsActive) _active.Add(entity);
        }
        _activeDirty = false;
    }
}

internal sealed class BenchEntity
{
    public bool IsActive { get; init; }
    public long Ticks { get; set; }
    public void Update() => Ticks++;
}
