var heroine = new Heroine();

Console.WriteLine("依次输入：B（跳）→ Down（速降）→ B（应被忽略）");
heroine.HandleInput(Input.PressB);
heroine.HandleInput(Input.PressDown);
heroine.HandleInput(Input.PressB);
Console.WriteLine($"当前唯一状态：{heroine.State}，二段跳次数：{heroine.AirJumpCount}");

Console.WriteLine("换一组输入：Down（下蹲）→ B（忽略）→ 松开 Down（站起）");
heroine.Reset();
heroine.HandleInput(Input.PressDown);
heroine.HandleInput(Input.PressB);
heroine.HandleInput(Input.ReleaseDown);
Console.WriteLine($"当前唯一状态：{heroine.State}");

internal enum Input
{
    PressB,
    PressDown,
    ReleaseDown
}

internal enum HeroineState
{
    Standing,
    Jumping,
    Ducking,
    Diving
}

internal sealed class Heroine
{
    public HeroineState State { get; private set; } = HeroineState.Standing;
    public int AirJumpCount { get; private set; }

    public void Reset()
    {
        State = HeroineState.Standing;
        AirJumpCount = 0;
    }

    public void HandleInput(Input input)
    {
        // 先确定唯一状态，再处理输入，不可能同时处于 Jumping 和 Diving。
        switch (State)
        {
            case HeroineState.Standing:
                switch (input)
                {
                    case Input.PressB:
                        State = HeroineState.Jumping;
                        Console.WriteLine("  Standing + B → Jumping");
                        break;
                    case Input.PressDown:
                        State = HeroineState.Ducking;
                        Console.WriteLine("  Standing + Down → Ducking");
                        break;
                    default:
                        Ignore(input);
                        break;
                }
                break;

            case HeroineState.Jumping:
                switch (input)
                {
                    case Input.PressDown:
                        State = HeroineState.Diving;
                        Console.WriteLine("  Jumping + Down → Diving");
                        break;
                    case Input.PressB when AirJumpCount == 0:
                        AirJumpCount++;
                        Console.WriteLine("  Jumping + B → 二段跳（仍是 Jumping）");
                        break;
                    default:
                        Ignore(input);
                        break;
                }
                break;

            case HeroineState.Ducking:
                if (input == Input.ReleaseDown)
                {
                    State = HeroineState.Standing;
                    Console.WriteLine("  Ducking + ReleaseDown → Standing");
                }
                else
                {
                    Ignore(input);
                }
                break;

            case HeroineState.Diving:
                Ignore(input);
                break;
        }
    }

    private void Ignore(Input input) => Console.WriteLine($"  {State} + {input}：忽略非法输入");
}
