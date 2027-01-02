using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 2. 栈式虚拟机：字面量、算术与组合 ===");
var player = new Wizard("玩家", health: 45, agility: 7, wisdom: 11);
var effects = new GameEffects();
var wizards = new[] { player };

// 后缀顺序：生命 (敏捷 智慧 +) 2 / +，再写回生命并播放效果。
byte[] healingSpell = new SpellBuilder()
    .Emit(OpCode.GetHealth)
    .Emit(OpCode.GetAgility)
    .Emit(OpCode.GetWisdom)
    .Emit(OpCode.Add)
    .Literal(2)
    .Emit(OpCode.Divide)
    .Emit(OpCode.Add)
    .Emit(OpCode.SetHealth)
    .Emit(OpCode.PlaySound)
    .Emit(OpCode.SpawnParticles)
    .Build();

Console.WriteLine($"治疗术：{Convert.ToHexString(healingSpell)}（{healingSpell.Length} 字节）");
var vm = new VirtualMachine { Trace = true };
var executed = vm.Execute(healingSpell, wizards, effects);
Console.WriteLine($"最终：{player}；执行={executed} 条指令，栈深={vm.StackDepth}");
Console.WriteLine($"效果：音效={effects.LastSound}，粒子={effects.ParticleCount}");

internal enum OpCode : byte
{
    SetHealth = 0x00,
    GetHealth = 0x01,
    SetAgility = 0x02,
    GetAgility = 0x03,
    SetWisdom = 0x04,
    GetWisdom = 0x05,
    PlaySound = 0x06,
    SpawnParticles = 0x07,
    Literal = 0x08,
    Add = 0x09,
    Divide = 0x0A
}

internal sealed class SpellBuilder
{
    private readonly List<byte> _code = [];

    public SpellBuilder Emit(OpCode op)
    {
        _code.Add((byte)op);
        return this;
    }

    public SpellBuilder Literal(byte value)
    {
        Emit(OpCode.Literal);
        _code.Add(value);
        return this;
    }

    public byte[] Build() => _code.ToArray();
}

internal sealed class VirtualMachine
{
    private const int MaxStack = 128;
    private readonly int[] _stack = new int[MaxStack];
    private int _sp;

    public bool Trace { get; init; }
    public int StackDepth => _sp;

    public int Execute(byte[] code, Wizard[] wizards, GameEffects effects)
    {
        _sp = 0;
        var pc = 0;
        var executed = 0;
        while (pc < code.Length)
        {
            var start = pc;
            var op = (OpCode)code[pc++];
            executed++;
            switch (op)
            {
                case OpCode.Literal: Push(code[pc++]); break;
                case OpCode.SetHealth: wizards[0].Health = Pop(); break;
                case OpCode.GetHealth: Push(wizards[0].Health); break;
                case OpCode.SetAgility: wizards[0].Agility = Pop(); break;
                case OpCode.GetAgility: Push(wizards[0].Agility); break;
                case OpCode.SetWisdom: wizards[0].Wisdom = Pop(); break;
                case OpCode.GetWisdom: Push(wizards[0].Wisdom); break;
                case OpCode.PlaySound: effects.PlaySound("治疗术"); break;
                case OpCode.SpawnParticles: effects.SpawnParticles(24); break;
                case OpCode.Add:
                {
                    var right = Pop();
                    var left = Pop();
                    Push(left + right);
                    break;
                }
                case OpCode.Divide:
                {
                    var right = Pop();
                    var left = Pop();
                    if (right == 0) throw new DivideByZeroException("法术不能除以 0");
                    Push(left / right);
                    break;
                }
                default: throw new InvalidOperationException($"未知操作码：{code[start]:X2}");
            }

            if (Trace)
            {
                Console.WriteLine($"PC={start,2}，{op,-14} 栈=[{StackText()}]，生命={wizards[0].Health}");
            }
        }
        return executed;
    }

    private void Push(int value)
    {
        if (_sp >= MaxStack) throw new InvalidOperationException("操作数栈溢出");
        _stack[_sp++] = value;
    }

    private int Pop()
    {
        if (_sp == 0) throw new InvalidOperationException("操作数栈下溢");
        return _stack[--_sp];
    }

    private string StackText() => string.Join("，", _stack.Take(_sp));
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
