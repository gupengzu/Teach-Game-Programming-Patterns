Console.WriteLine("一、并发状态机：动作与装备互不顶替");
var concurrent = new ConcurrentHero();
var actionCount = Enum.GetValues<ActionKind>().Length;
var equipmentCount = Enum.GetValues<EquipmentKind>().Length;
Console.WriteLine($"  合并要写 {actionCount}×{equipmentCount}={actionCount * equipmentCount} 种组合；拆开只维护 {actionCount}+{equipmentCount}={actionCount + equipmentCount} 个状态");
concurrent.Handle(ConcurrentInput.PressB);
concurrent.Handle(ConcurrentInput.ToggleEquipment);
Console.WriteLine($"  当前组合：{concurrent.Action} + {concurrent.Equipment}");
concurrent.Handle(ConcurrentInput.PressDown);

Console.WriteLine("二、分层状态机：Running 复用 OnGround 的输入规则");
var layered = new LayeredHero();
layered.ChangeState(new RunningState());
layered.Handle(LayeredInput.PressB);
layered.ChangeState(new RunningState());
layered.Handle(LayeredInput.PressDown);

Console.WriteLine("三、下推状态机：开火结束后回到被中断的动作");
var pushdown = new PushdownHero();
pushdown.Handle(PushInput.PressB);
var interrupted = pushdown.Current;
pushdown.Handle(PushInput.Fire);
pushdown.FinishFire();
Console.WriteLine($"  Pop 恢复了原跳跃对象：{ReferenceEquals(interrupted, pushdown.Current)}");

internal enum ConcurrentInput { PressB, PressDown, ToggleEquipment }
internal enum ActionKind { Standing, Jumping, Ducking }
internal enum EquipmentKind { Unarmed, Armed }

internal sealed class ConcurrentHero
{
    public ActionKind Action { get; private set; } = ActionKind.Standing;
    public EquipmentKind Equipment { get; private set; } = EquipmentKind.Unarmed;

    public void Handle(ConcurrentInput input)
    {
        // 装备机先消费自己的输入，避免同一次按键驱动两台状态机。
        if (input == ConcurrentInput.ToggleEquipment)
        {
            Equipment = Equipment == EquipmentKind.Unarmed ? EquipmentKind.Armed : EquipmentKind.Unarmed;
            Console.WriteLine($"  装备机消费 ToggleEquipment → {Equipment}");
            return;
        }

        switch (Action, input)
        {
            case (ActionKind.Standing, ConcurrentInput.PressB):
                Action = ActionKind.Jumping;
                Console.WriteLine("  动作机：Standing + B → Jumping");
                break;
            case (ActionKind.Standing, ConcurrentInput.PressDown):
                Action = ActionKind.Ducking;
                Console.WriteLine("  动作机：Standing + Down → Ducking");
                break;
            case (ActionKind.Ducking, ConcurrentInput.PressB):
                Action = ActionKind.Standing;
                Console.WriteLine("  动作机：Ducking + B → Standing");
                break;
            default:
                Console.WriteLine($"  动作机忽略 {input}，装备仍为 {Equipment}");
                break;
        }
    }
}

internal enum LayeredInput { PressB, PressDown }

internal abstract class LayeredState
{
    public abstract string Name { get; }

    public virtual void Handle(LayeredHero heroine, LayeredInput input) =>
        Console.WriteLine($"  {Name} 忽略 {input}");
}

internal abstract class OnGroundState : LayeredState
{
    public override void Handle(LayeredHero heroine, LayeredInput input)
    {
        switch (input)
        {
            case LayeredInput.PressB:
                Console.WriteLine($"  {Name} 没有重写 B，交给 OnGround → Jumping");
                heroine.ChangeState(new JumpingLayeredState());
                break;
            case LayeredInput.PressDown:
                Console.WriteLine($"  {Name} 没有重写 Down，交给 OnGround → Ducking");
                heroine.ChangeState(new DuckingLayeredState());
                break;
        }
    }
}

internal sealed class StandingLayeredState : OnGroundState
{
    public override string Name => "Standing";
}

internal sealed class RunningState : OnGroundState
{
    public override string Name => "Running";
}

internal sealed class JumpingLayeredState : LayeredState
{
    public override string Name => "Jumping";
}

internal sealed class DuckingLayeredState : LayeredState
{
    public override string Name => "Ducking";
}

internal sealed class LayeredHero
{
    public LayeredState Current { get; private set; } = new StandingLayeredState();

    public void ChangeState(LayeredState next)
    {
        Current = next;
        Console.WriteLine($"  当前分层状态：{Current.Name}");
    }

    public void Handle(LayeredInput input) => Current.Handle(this, input);
}

internal enum PushInput { PressB, Fire }

internal interface IActionState
{
    string Name { get; }
}

internal sealed class StandingPushState : IActionState
{
    public static StandingPushState Shared { get; } = new();
    public string Name => "Standing";
}

internal sealed class JumpingPushState : IActionState
{
    public static JumpingPushState Shared { get; } = new();
    public string Name => "Jumping";
}

internal sealed class FiringPushState : IActionState
{
    public string Name => "Firing";
}

internal sealed class PushdownHero
{
    private readonly Stack<IActionState> _history = new();
    public IActionState Current { get; private set; } = StandingPushState.Shared;

    public void Handle(PushInput input)
    {
        switch (input)
        {
            case PushInput.PressB when Current == StandingPushState.Shared:
                Change(JumpingPushState.Shared);
                break;
            case PushInput.Fire when Current is not FiringPushState:
                _history.Push(Current);
                Console.WriteLine($"  Push {Current.Name}，进入 Firing");
                Change(new FiringPushState());
                break;
            default:
                Console.WriteLine($"  {Current.Name} 忽略 {input}");
                break;
        }
    }

    public void FinishFire()
    {
        if (Current is FiringPushState && _history.Count > 0)
        {
            Console.WriteLine("  开火动画结束，Pop 历史状态");
            Change(_history.Pop());
        }
    }

    private void Change(IActionState next)
    {
        Current = next;
        Console.WriteLine($"  当前动作：{Current.Name}");
    }
}
