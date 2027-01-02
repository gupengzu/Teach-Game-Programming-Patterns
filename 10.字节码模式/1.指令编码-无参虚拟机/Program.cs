using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 1. 指令编码：无参数虚拟机 ===");
var player = new Wizard("玩家", health: 45, agility: 7, wisdom: 11);
var effects = new GameEffects();
var wizards = new[] { player };

// 每个操作码只占一个字节；GetHealth 在这里只负责重新读取当前生命。
byte[] curse =
[
    (byte)OpCode.GetHealth,
    (byte)OpCode.PlaySound,
    (byte)OpCode.SpawnParticles,
    (byte)OpCode.SetHealth
];

Console.WriteLine($"诅咒字节码：{Convert.ToHexString(curse)}（{curse.Length} 字节）");
var vm = new VirtualMachine { Trace = true };
vm.Execute(curse, wizards, effects);
Console.WriteLine($"最终：{player}；音效={effects.LastSound}；粒子={effects.ParticleCount}");
Console.WriteLine("限制：SetHealth 只能把 0 号巫师的生命设为 0，无法组合出 45+(7+11)/2。");

internal enum OpCode : byte
{
    SetHealth = 0x00,
    GetHealth = 0x01,
    SetAgility = 0x02,
    GetAgility = 0x03,
    SetWisdom = 0x04,
    GetWisdom = 0x05,
    PlaySound = 0x06,
    SpawnParticles = 0x07
}

internal sealed class VirtualMachine
{
    public bool Trace { get; init; }

    public void Execute(byte[] code, Wizard[] wizards, GameEffects effects)
    {
        for (var pc = 0; pc < code.Length; pc++)
        {
            var op = (OpCode)code[pc];
            switch (op)
            {
                case OpCode.SetHealth: wizards[0].Health = 0; break;
                case OpCode.GetHealth: wizards[0].Health = wizards[0].Health; break;
                case OpCode.SetAgility: wizards[0].Agility = 0; break;
                case OpCode.GetAgility: wizards[0].Agility = wizards[0].Agility; break;
                case OpCode.SetWisdom: wizards[0].Wisdom = 0; break;
                case OpCode.GetWisdom: wizards[0].Wisdom = wizards[0].Wisdom; break;
                case OpCode.PlaySound: effects.PlaySound("诅咒"); break;
                case OpCode.SpawnParticles: effects.SpawnParticles(24); break;
                default: throw new InvalidOperationException($"未知操作码：{code[pc]:X2}");
            }

            if (Trace) Console.WriteLine($"PC={pc}，{op,-14} 玩家生命={wizards[0].Health}");
        }
    }
}

internal sealed class Wizard
{
    public Wizard(string name, int health, int agility, int wisdom)
    {
        Name = name;
        Health = health;
        Agility = agility;
        Wisdom = wisdom;
    }

    public string Name { get; }
    public int Health { get; set; }
    public int Agility { get; set; }
    public int Wisdom { get; set; }
    public override string ToString() => $"{Name}(生命={Health}，敏捷={Agility}，智慧={Wisdom})";
}

internal sealed class GameEffects
{
    public string LastSound { get; private set; } = "无";
    public int ParticleCount { get; private set; }
    public void PlaySound(string sound) => LastSound = sound;
    public void SpawnParticles(int count) => ParticleCount += count;
}
