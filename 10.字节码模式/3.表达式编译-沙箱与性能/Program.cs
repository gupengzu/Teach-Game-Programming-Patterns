using System.Diagnostics;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 3. 表达式编译、安全沙箱与性能 ===");
const string source =
    "health = getHealth() + (getAgility() + getWisdom()) / 2; playSound(); spawnParticles();";
var spell = SpellCompiler.Compile(source);
Console.WriteLine($"源表达式：{source}");
Console.WriteLine($"生成字节码：{Convert.ToHexString(spell.Code)}（{spell.Code.Length} 字节）");

var player = new Wizard("玩家", 45, 7, 11);
var wizards = new[] { player };
var effects = new GameEffects();
var vm = new VirtualMachine();
var result = vm.Execute(spell.Code, wizards, effects, instructionBudget: 100);
Console.WriteLine($"合法法术：成功={result.Success}，执行={result.Executed} 条，栈深={result.StackDepth}，" +
                  $"生命={player.Health}，音效={effects.LastSound}，粒子={effects.ParticleCount}");

Reject("未知指令", [0xFE]);
Reject("栈下溢", [(byte)OpCode.Add, (byte)OpCode.Halt]);
Reject("除数为零", [(byte)OpCode.Literal, 1, (byte)OpCode.Literal, 0,
    (byte)OpCode.Divide, (byte)OpCode.Halt]);
Reject("无限跳转", [(byte)OpCode.Jump, 0], budget: 20);
Reject("跳转越界", [(byte)OpCode.Jump, 99]);
RunBenchmark(spell, player, effects);

void Reject(string name, byte[] code, int budget = 100)
{
    player.Reset();
    effects.Reset();
    var rejected = vm.Execute(code, wizards, effects, budget);
    Console.WriteLine($"{name}：成功={rejected.Success}，原因={rejected.Error}，" +
                      $"执行={rejected.Executed} 条，生命={player.Health}");
}

static void RunBenchmark(CompiledSpell spell, Wizard player, GameEffects effects)
{
    const int iterations = 200_000;
    var wizards = new[] { player };
    var vm = new VirtualMachine();

    // 两条路径都先热身；字节码只预校验一次，VM 与栈在每轮之间复用。
    for (var index = 0; index < 2_000; index++)
    {
        player.Reset();
        effects.Reset();
        spell.Program.Execute(player, effects);
        player.Reset();
        effects.Reset();
        var warmup = vm.ExecuteValidated(spell.Code, wizards, effects, 100);
        if (!warmup.Success) throw new InvalidOperationException(warmup.Error);
    }

    long astChecksum = 0;
    var stopwatch = Stopwatch.StartNew();
    for (var index = 0; index < iterations; index++)
    {
        player.Reset();
        effects.Reset();
        spell.Program.Execute(player, effects);
        astChecksum += player.Health;
    }
    stopwatch.Stop();
    var astMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

    long bytecodeChecksum = 0;
    stopwatch.Restart();
    for (var index = 0; index < iterations; index++)
    {
        player.Reset();
        effects.Reset();
        var executed = vm.ExecuteValidated(spell.Code, wizards, effects, 100);
        if (!executed.Success) throw new InvalidOperationException(executed.Error);
        bytecodeChecksum += player.Health;
    }
    stopwatch.Stop();
    var bytecodeMilliseconds = stopwatch.Elapsed.TotalMilliseconds;

    Console.WriteLine("\n-- 本机微基准（Release，各 200,000 次，不含编译，已热身） --");
    Console.WriteLine($"受信 AST 解释：{astMilliseconds:F2} ms，校验和={astChecksum:N0}");
    Console.WriteLine($"预校验字节码：{bytecodeMilliseconds:F2} ms，校验和={bytecodeChecksum:N0}");
    Console.WriteLine("复用同一 VM 与栈；结果仅描述本机这组表达式，耗时随机器和负载变化。");
}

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
    Divide = 0x0A,
    Jump = 0x0B,
    Halt = 0x0C
}

internal readonly record struct VmResult(bool Success, string Error, int Executed, int StackDepth);

internal sealed class VmException(string message) : Exception(message);

internal sealed class VirtualMachine
{
    private const int MaxStack = 128;
    private const int MaxCodeLength = 1024;
    private readonly int[] _stack = new int[MaxStack];
    private int _sp;
    private int _executed;

    public VmResult Execute(byte[] code, Wizard[] wizards, GameEffects effects, int instructionBudget)
    {
        _sp = 0;
        _executed = 0;
        try
        {
            Validate(code);
            return Run(code, wizards, effects, instructionBudget);
        }
        catch (VmException exception)
        {
            return new VmResult(false, exception.Message, _executed, _sp);
        }
    }

    // 仅供已经通过 Validate 的受信程序使用，避免每次施法重复扫描字节码。
    public VmResult ExecuteValidated(byte[] code, Wizard[] wizards, GameEffects effects, int instructionBudget)
    {
        _sp = 0;
        _executed = 0;
        try
        {
            return Run(code, wizards, effects, instructionBudget);
        }
        catch (VmException exception)
        {
            return new VmResult(false, exception.Message, _executed, _sp);
        }
    }

    private static void Validate(byte[] code)
    {
        if (code.Length == 0) throw new VmException("字节码不能为空");
        if (code.Length > MaxCodeLength) throw new VmException($"字节码超过 {MaxCodeLength} 字节上限");

        var boundaries = new HashSet<int>();
        var jumps = new List<int>();
        var pc = 0;
        while (pc < code.Length)
        {
            boundaries.Add(pc);
            var op = Decode(code[pc++]);
            if (op == OpCode.Literal)
            {
                if (pc >= code.Length) throw new VmException("Literal 缺少操作数");
                pc++;
            }
            else if (op == OpCode.Jump)
            {
                if (pc >= code.Length) throw new VmException("Jump 缺少目标地址");
                jumps.Add(code[pc++]);
            }
        }

        foreach (var target in jumps)
        {
            if (!boundaries.Contains(target)) throw new VmException($"跳转目标 {target} 不是有效指令边界");
        }
    }

    private VmResult Run(byte[] code, Wizard[] wizards, GameEffects effects, int instructionBudget)
    {
        if (wizards.Length == 0) return Failure("没有可控制的巫师");
        if (instructionBudget <= 0) return Failure("指令预算必须大于 0");

        var pc = 0;
        while (pc < code.Length)
        {
            if (_executed >= instructionBudget) return Failure($"超过指令预算 {instructionBudget}");
            var op = Decode(code[pc++]);
            _executed++;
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
                    if (right == 0) throw new VmException("除数不能为 0");
                    Push(left / right);
                    break;
                }
                case OpCode.Jump: pc = code[pc]; break;
                case OpCode.Halt: return Finish();
            }
        }
        return Finish();
    }

    private VmResult Finish()
    {
        return _sp == 0
            ? new VmResult(true, string.Empty, _executed, _sp)
            : Failure($"结束时操作数栈仍有 {_sp} 个值");
    }

    private VmResult Failure(string message) => new(false, message, _executed, _sp);

    private static OpCode Decode(byte value)
    {
        if (!Enum.IsDefined(typeof(OpCode), value)) throw new VmException($"未知操作码 0x{value:X2}");
        return (OpCode)value;
    }

    private void Push(int value)
    {
        if (_sp >= MaxStack) throw new VmException($"操作数栈超过 {MaxStack} 层上限");
        _stack[_sp++] = value;
    }

    private int Pop()
    {
        if (_sp == 0) throw new VmException("操作数栈下溢");
        return _stack[--_sp];
    }
}

internal enum Stat { Health, Agility, Wisdom }

internal abstract record Expression
{
    public abstract int Evaluate(Wizard wizard);
    public abstract void Emit(BytecodeWriter writer);
}

internal sealed record LiteralExpression(int Value) : Expression
{
    public override int Evaluate(Wizard wizard) => Value;

    public override void Emit(BytecodeWriter writer)
    {
        if (Value < 0 || Value > byte.MaxValue)
            throw new FormatException("当前编码只支持 0～255 的字面量");
        writer.Literal((byte)Value);
    }
}

internal sealed record ReadExpression(Stat Stat) : Expression
{
    public override int Evaluate(Wizard wizard) => Stat switch
    {
        Stat.Health => wizard.Health,
        Stat.Agility => wizard.Agility,
        Stat.Wisdom => wizard.Wisdom,
        _ => throw new FormatException("未知属性")
    };

    public override void Emit(BytecodeWriter writer) => writer.Emit(Stat switch
    {
        Stat.Health => OpCode.GetHealth,
        Stat.Agility => OpCode.GetAgility,
        Stat.Wisdom => OpCode.GetWisdom,
        _ => throw new FormatException("未知属性")
    });
}

internal sealed record BinaryExpression(char Operator, Expression Left, Expression Right) : Expression
{
    public override int Evaluate(Wizard wizard)
    {
        var left = Left.Evaluate(wizard);
        var right = Right.Evaluate(wizard);
        return Operator switch
        {
            '+' => left + right,
            '/' when right != 0 => left / right,
            '/' => throw new DivideByZeroException("除数不能为 0"),
            _ => throw new FormatException("未知运算符")
        };
    }

    public override void Emit(BytecodeWriter writer)
    {
        Left.Emit(writer);
        Right.Emit(writer);
        writer.Emit(Operator == '+' ? OpCode.Add : OpCode.Divide);
    }
}

internal abstract record Statement
{
    public abstract void Execute(Wizard wizard, GameEffects effects);
    public abstract void Emit(BytecodeWriter writer);
}

internal sealed record WriteStatement(Stat Target, Expression Value) : Statement
{
    public override void Execute(Wizard wizard, GameEffects effects)
    {
        var value = Value.Evaluate(wizard);
        switch (Target)
        {
            case Stat.Health: wizard.Health = value; break;
            case Stat.Agility: wizard.Agility = value; break;
            case Stat.Wisdom: wizard.Wisdom = value; break;
        }
    }

    public override void Emit(BytecodeWriter writer)
    {
        Value.Emit(writer);
        writer.Emit(Target switch
        {
            Stat.Health => OpCode.SetHealth,
            Stat.Agility => OpCode.SetAgility,
            Stat.Wisdom => OpCode.SetWisdom,
            _ => throw new FormatException("未知属性")
        });
    }
}

internal sealed record EffectStatement(OpCode Effect) : Statement
{
    public override void Execute(Wizard wizard, GameEffects effects)
    {
        if (Effect == OpCode.PlaySound) effects.PlaySound("治疗术");
        else effects.SpawnParticles(24);
    }

    public override void Emit(BytecodeWriter writer) => writer.Emit(Effect);
}

internal sealed record SpellProgram(IReadOnlyList<Statement> Statements)
{
    public void Execute(Wizard wizard, GameEffects effects)
    {
        foreach (var statement in Statements) statement.Execute(wizard, effects);
    }

    public void Emit(BytecodeWriter writer)
    {
        foreach (var statement in Statements) statement.Emit(writer);
    }
}

internal sealed record CompiledSpell(byte[] Code, SpellProgram Program);

internal sealed class BytecodeWriter
{
    private readonly List<byte> _code = [];
    public void Emit(OpCode op) => _code.Add((byte)op);

    public void Literal(byte value)
    {
        Emit(OpCode.Literal);
        _code.Add(value);
    }

    public byte[] ToArray() => _code.ToArray();
}

internal static class SpellCompiler
{
    public static CompiledSpell Compile(string source)
    {
        var program = new Parser(Lexer.Tokenize(source)).ParseProgram();
        var writer = new BytecodeWriter();
        program.Emit(writer);
        writer.Emit(OpCode.Halt);
        return new CompiledSpell(writer.ToArray(), program);
    }
}

internal enum TokenKind { Identifier, Number, Plus, Slash, LeftParen, RightParen, Equal, Semicolon, End }
internal readonly record struct Token(TokenKind Kind, string Text, int Position);

internal static class Lexer
{
    public static IReadOnlyList<Token> Tokenize(string source)
    {
        var tokens = new List<Token>();
        var index = 0;
        while (index < source.Length)
        {
            if (char.IsWhiteSpace(source[index])) { index++; continue; }
            var start = index;
            if (char.IsLetter(source[index]))
            {
                while (index < source.Length && char.IsLetterOrDigit(source[index])) index++;
                tokens.Add(new Token(TokenKind.Identifier, source[start..index], start));
                continue;
            }
            if (char.IsDigit(source[index]))
            {
                while (index < source.Length && char.IsDigit(source[index])) index++;
                tokens.Add(new Token(TokenKind.Number, source[start..index], start));
                continue;
            }

            var kind = source[index] switch
            {
                '+' => TokenKind.Plus,
                '/' => TokenKind.Slash,
                '(' => TokenKind.LeftParen,
                ')' => TokenKind.RightParen,
                '=' => TokenKind.Equal,
                ';' => TokenKind.Semicolon,
                _ => throw new FormatException($"位置 {index} 有无法识别的字符 {source[index]}")
            };
            tokens.Add(new Token(kind, source[index].ToString(), index));
            index++;
        }
        tokens.Add(new Token(TokenKind.End, string.Empty, source.Length));
        return tokens;
    }
}

internal sealed class Parser(IReadOnlyList<Token> tokens)
{
    private int _index;
    private Token Current => tokens[_index];

    public SpellProgram ParseProgram()
    {
        var statements = new List<Statement>();
        while (Current.Kind != TokenKind.End)
        {
            if (Current.Kind == TokenKind.Identifier &&
                (Current.Text == "playSound" || Current.Text == "spawnParticles"))
                statements.Add(ParseEffect());
            else
                statements.Add(ParseAssignment());
        }
        return new SpellProgram(statements);
    }

    private Statement ParseEffect()
    {
        var name = Expect(TokenKind.Identifier).Text;
        Expect(TokenKind.LeftParen);
        Expect(TokenKind.RightParen);
        Expect(TokenKind.Semicolon);
        return new EffectStatement(name == "playSound" ? OpCode.PlaySound : OpCode.SpawnParticles);
    }

    private Statement ParseAssignment()
    {
        var name = Expect(TokenKind.Identifier).Text;
        var target = name switch
        {
            "health" => Stat.Health,
            "agility" => Stat.Agility,
            "wisdom" => Stat.Wisdom,
            _ => throw new FormatException($"不能给未知属性 {name} 赋值")
        };
        Expect(TokenKind.Equal);
        var value = ParseExpression();
        Expect(TokenKind.Semicolon);
        return new WriteStatement(target, value);
    }

    private Expression ParseExpression()
    {
        var left = ParseDivision();
        while (Match(TokenKind.Plus))
            left = new BinaryExpression('+', left, ParseDivision());
        return left;
    }

    private Expression ParseDivision()
    {
        var left = ParsePrimary();
        while (Match(TokenKind.Slash))
            left = new BinaryExpression('/', left, ParsePrimary());
        return left;
    }

    private Expression ParsePrimary()
    {
        if (Match(TokenKind.Number))
        {
            var token = tokens[_index - 1];
            if (!int.TryParse(token.Text, out var value)) throw new FormatException("数字超出整数范围");
            return new LiteralExpression(value);
        }

        if (Match(TokenKind.Identifier))
        {
            var name = tokens[_index - 1].Text;
            Expect(TokenKind.LeftParen);
            Expect(TokenKind.RightParen);
            return name switch
            {
                "getHealth" => new ReadExpression(Stat.Health),
                "getAgility" => new ReadExpression(Stat.Agility),
                "getWisdom" => new ReadExpression(Stat.Wisdom),
                _ => throw new FormatException($"未知函数 {name}")
            };
        }

        if (Match(TokenKind.LeftParen))
        {
            var expression = ParseExpression();
            Expect(TokenKind.RightParen);
            return expression;
        }
        throw new FormatException($"位置 {Current.Position} 缺少数字、函数或括号表达式");
    }

    private bool Match(TokenKind kind)
    {
        if (Current.Kind != kind) return false;
        _index++;
        return true;
    }

    private Token Expect(TokenKind kind)
    {
        if (Current.Kind != kind)
            throw new FormatException($"位置 {Current.Position} 需要 {kind}，实际为 {Current.Kind}");
        return tokens[_index++];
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
    public void Reset() { Health = 45; Agility = 7; Wisdom = 11; }
}

internal sealed class GameEffects
{
    public string LastSound { get; private set; } = "无";
    public int ParticleCount { get; private set; }
    public void PlaySound(string sound) => LastSound = sound;
    public void SpawnParticles(int count) => ParticleCount += count;
    public void Reset() { LastSound = "无"; ParticleCount = 0; }
}
