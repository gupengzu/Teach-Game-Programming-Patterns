var first = new Heroine("甲");
var second = new Heroine("乙");
Console.WriteLine($"两人共享 Standing 状态对象：{ReferenceEquals(first.CurrentState, second.CurrentState)}");

Console.WriteLine("错开一帧进入下蹲，分别充能：");
first.HandleInput(Input.PressDown);
first.Update();
second.HandleInput(Input.PressDown);
second.Update();
first.Update();
second.Update();
first.Update();
Console.WriteLine($"充能帧数：甲={first.Ducking.ChargeFrames}，乙={second.Ducking.ChargeFrames}");
second.Update();
Console.WriteLine($"两人各有 Ducking 实例：{!ReferenceEquals(first.Ducking, second.Ducking)}");

Console.WriteLine("状态切换统一执行 Exit 与 Enter：");
first.HandleInput(Input.ReleaseDown);
first.HandleInput(Input.PressB);
first.HandleInput(Input.PressDown);
first.HandleInput(Input.PressB);
Console.WriteLine($"甲最终状态：{first.CurrentState.Name}");

internal enum Input
{
    PressB,
    PressDown,
    ReleaseDown
}

internal interface IHeroineState
{
    string Name { get; }
    void Enter(Heroine heroine);
    void Exit(Heroine heroine) { }
    IHeroineState? HandleInput(Heroine heroine, Input input);
    void Update(Heroine heroine) { }
}

internal sealed class Heroine
{
    public Heroine(string name)
    {
        Name = name;
        CurrentState = StandingState.Shared;
        CurrentState.Enter(this);
    }

    public string Name { get; }
    public IHeroineState CurrentState { get; private set; }
    public DuckingState Ducking { get; } = new();

    public void HandleInput(Input input)
    {
        // 状态对象决定下一个状态，英雄只负责切换，不再写巨型 switch。
        var next = CurrentState.HandleInput(this, input);
        if (next is not null && !ReferenceEquals(next, CurrentState))
        {
            CurrentState.Exit(this);
            CurrentState = next;
            CurrentState.Enter(this);
        }
    }

    public void Update() => CurrentState.Update(this);

    public void Ignore(Input input) => Console.WriteLine($"  [{Name}] {CurrentState.Name} + {input}：忽略");
}

internal sealed class StandingState : IHeroineState
{
    public static StandingState Shared { get; } = new();
    private StandingState() { }
    public string Name => "Standing";

    public void Enter(Heroine heroine) => Console.WriteLine($"  [{heroine.Name}] Enter Standing，贴图：站立");

    public IHeroineState? HandleInput(Heroine heroine, Input input) => input switch
    {
        Input.PressB => JumpingState.Shared,
        Input.PressDown => heroine.Ducking,
        _ => IgnoreAndStay(heroine, input)
    };

    private static IHeroineState? IgnoreAndStay(Heroine heroine, Input input)
    {
        heroine.Ignore(input);
        return null;
    }
}

internal sealed class JumpingState : IHeroineState
{
    public static JumpingState Shared { get; } = new();
    private JumpingState() { }
    public string Name => "Jumping";

    public void Enter(Heroine heroine) => Console.WriteLine($"  [{heroine.Name}] Enter Jumping，贴图：跳跃");

    public IHeroineState? HandleInput(Heroine heroine, Input input)
    {
        if (input == Input.PressDown)
        {
            return DivingState.Shared;
        }

        heroine.Ignore(input);
        return null;
    }
}

internal sealed class DivingState : IHeroineState
{
    public static DivingState Shared { get; } = new();
    private DivingState() { }
    public string Name => "Diving";

    public void Enter(Heroine heroine) => Console.WriteLine($"  [{heroine.Name}] Enter Diving，贴图：速降");

    public IHeroineState? HandleInput(Heroine heroine, Input input)
    {
        heroine.Ignore(input);
        return null;
    }
}

internal sealed class DuckingState : IHeroineState
{
    public string Name => "Ducking";
    public int ChargeFrames { get; private set; }

    public void Enter(Heroine heroine)
    {
        ChargeFrames = 0;
        Console.WriteLine($"  [{heroine.Name}] Enter Ducking，贴图：下蹲，充能归零");
    }

    public void Exit(Heroine heroine) => Console.WriteLine($"  [{heroine.Name}] Exit Ducking，停止充能");

    public IHeroineState? HandleInput(Heroine heroine, Input input)
    {
        if (input == Input.ReleaseDown)
        {
            return StandingState.Shared;
        }

        heroine.Ignore(input);
        return null;
    }

    public void Update(Heroine heroine)
    {
        ChargeFrames++;
        Console.WriteLine($"  [{heroine.Name}] 下蹲充能：{ChargeFrames}/3");
        if (ChargeFrames == 3)
        {
            Console.WriteLine($"  [{heroine.Name}] 超级炸弹已准备好");
        }
    }
}
