using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 0. 改进前：法术硬编码 ===");
var player = new Wizard("玩家", health: 45, agility: 7, wisdom: 11);
var effects = new GameEffects();
Console.WriteLine($"施法前：{player}");

// 公式、目标、音效和粒子效果都固定写在 C# 方法里。
HardcodedSpells.CastHealingWord(player, effects);
Console.WriteLine($"施法后：{player}");
Console.WriteLine($"效果：音效={effects.LastSound}，粒子={effects.ParticleCount}");
Console.WriteLine("若把除数 2 调成 3，必须修改 C#、重新编译并重新发布可执行文件。");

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

    public override string ToString() =>
        $"{Name}(生命={Health}，敏捷={Agility}，智慧={Wisdom})";
}

internal static class HardcodedSpells
{
    public static void CastHealingWord(Wizard target, GameEffects effects)
    {
        target.Health = target.Health + (target.Agility + target.Wisdom) / 2;
        effects.PlaySound("治疗术");
        effects.SpawnParticles(24);
    }
}

internal sealed class GameEffects
{
    public string LastSound { get; private set; } = "无";
    public int ParticleCount { get; private set; }
    public void PlaySound(string sound) => LastSound = sound;
    public void SpawnParticles(int count) => ParticleCount += count;
}
