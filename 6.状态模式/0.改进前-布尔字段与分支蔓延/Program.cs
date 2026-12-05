var heroine = new Heroine();

Console.WriteLine("依次输入：B（跳）→ Down（速降）→ B（应被忽略）");
heroine.HandleInput(Input.PressB);
heroine.HandleInput(Input.PressDown);
heroine.HandleInput(Input.PressB);

Console.WriteLine($"最终布尔值：IsJumping={heroine.IsJumping}，IsDucking={heroine.IsDucking}，IsDiving={heroine.IsDiving}");
Console.WriteLine($"二段跳次数：{heroine.AirJumpCount}");
Console.WriteLine("缺陷：二段跳分支漏查 IsDiving，速降中执行了非法二段跳。");

internal enum Input
{
    PressB,
    PressDown,
    ReleaseDown
}

internal sealed class Heroine
{
    public bool IsJumping { get; private set; }
    public bool IsDucking { get; private set; }
    public bool IsDiving { get; private set; }
    public int AirJumpCount { get; private set; }

    public void HandleInput(Input input)
    {
        switch (input)
        {
            case Input.PressB:
                if (!IsJumping && !IsDucking)
                {
                    IsJumping = true;
                    Console.WriteLine("  B：从地面跳起");
                }
                else if (IsJumping && !IsDucking)
                {
                    // 分支越加越多后，这里忘了检查 !IsDiving。
                    AirJumpCount++;
                    Console.WriteLine("  B：执行二段跳");
                }
                else
                {
                    Console.WriteLine("  B：忽略");
                }
                break;

            case Input.PressDown:
                if (!IsJumping && !IsDucking)
                {
                    IsDucking = true;
                    Console.WriteLine("  Down：下蹲");
                }
                else if (IsJumping && !IsDiving)
                {
                    IsDiving = true;
                    Console.WriteLine("  Down：开始速降");
                }
                else
                {
                    Console.WriteLine("  Down：忽略");
                }
                break;

            case Input.ReleaseDown:
                IsDucking = false;
                Console.WriteLine("  松开 Down：站起");
                break;
        }
    }
}
