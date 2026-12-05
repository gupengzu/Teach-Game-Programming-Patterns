# 6. 状态模式

> **一句话定义**
>
> 状态模式让对象把「当前状态下如何响应输入」委托给独立的状态对象；状态改变时，行为也随之改变。它常建立在有限状态机之上，但「有限状态机」和「状态对象」不是同一个概念。

本章沿用女英雄的跳跃、下蹲、速降示例，经历布尔字段、枚举状态机、状态对象，再扩展到并发、分层和下推状态机。代码为 .NET 8 控制台程序，无第三方依赖。

完整工程地址：[https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.%E7%8A%B6%E6%80%81%E6%A8%A1%E5%BC%8F](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.%E7%8A%B6%E6%80%81%E6%A8%A1%E5%BC%8F)

> 运行环境与通用运行方式见[仓库根目录的「环境准备与运行方式」](../README.md#环境准备与运行方式)。

**目录**

- [0. 改进前：布尔字段与分支蔓延](#0-改进前布尔字段与分支蔓延)
- [1. 改进一：枚举分支，有限状态机](#1-改进一枚举分支有限状态机)
- [2. 改进二：状态对象，委托与入口行为](#2-改进二状态对象委托与入口行为)
- [3. 改进三：并发、分层与下推](#3-改进三并发分层与下推)
- [4. 小结](#4-小结)

---

## 0. 改进前：布尔字段与分支蔓延

一台有限状态机通常有四样东西：一组固定状态、一个当前状态、一组输入、一张根据输入改变状态的转移规则。最朴素的代码往往没有显式写出它们，而是用几个布尔值勉强表示。

女英雄可以站立、跳跃、下蹲、速降。加入二段跳后，输入分支变成：

```csharp
if (!IsJumping && !IsDucking)
{
    IsJumping = true;
}
else if (IsJumping && !IsDucking)
{
    // 这里漏了 !IsDiving。
    AirJumpCount++;
}
```

每个新动作都要回头检查旧分支。布尔值还允许 `IsJumping=true` 与 `IsDiving=true` 同时存在，代码必须自己保证哪些组合合法。

运行 [0.改进前-布尔字段与分支蔓延](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/0.改进前-布尔字段与分支蔓延)，依次输入 B、Down、B，实测：

```text
依次输入：B（跳）→ Down（速降）→ B（应被忽略）
  B：从地面跳起
  Down：开始速降
  B：执行二段跳
最终布尔值：IsJumping=True，IsDucking=False，IsDiving=True
二段跳次数：1
缺陷：二段跳分支漏查 IsDiving，速降中执行了非法二段跳。
```

问题不在于程序员少写了一个条件，而在于结构鼓励这种遗漏：状态散落在多个字段中，合法性依靠每处分支反复维护。

> 完整代码：[0.改进前-布尔字段与分支蔓延](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/0.改进前-布尔字段与分支蔓延)

---

## 1. 改进一：枚举分支，有限状态机

先把互斥状态收进一个枚举字段：

```csharp
internal enum HeroineState
{
    Standing,
    Jumping,
    Ducking,
    Diving
}

public HeroineState State { get; private set; }
```

处理输入时先按当前状态分派，再处理具体按键：

```csharp
switch (State)
{
    case HeroineState.Jumping:
        if (input == Input.PressDown)
            State = HeroineState.Diving;
        break;

    case HeroineState.Diving:
        Ignore(input);
        break;
}
```

一个字段不可能同时是 `Jumping` 和 `Diving`，非法布尔组合从类型结构上消失。输入到转移的关系也变得可以逐条阅读。

运行 [1.枚举分支-有限状态机](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/1.枚举分支-有限状态机)，实测：

```text
依次输入：B（跳）→ Down（速降）→ B（应被忽略）
  Standing + B → Jumping
  Jumping + Down → Diving
  Diving + PressB：忽略非法输入
当前唯一状态：Diving，二段跳次数：0
换一组输入：Down（下蹲）→ B（忽略）→ 松开 Down（站起）
  Standing + Down → Ducking
  Ducking + PressB：忽略非法输入
  Ducking + ReleaseDown → Standing
当前唯一状态：Standing
```

同样的输入序列，二段跳次数从 1 变成 0。这里没有使用状态模式，只是显式有限状态机，但已经解决最直接的问题。

有限状态机适合状态集合固定、规则清晰的场合。它没有无限纸带或通用存储，不是图灵完全模型；这正是优势——容易枚举、验证和推理。代价是状态与输入增加后，嵌套 `switch` 仍会膨胀，贴图、充能等行为也会挤在同一个英雄类里。

> 完整代码：[1.枚举分支-有限状态机](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/1.枚举分支-有限状态机)

---

## 2. 改进二：状态对象，委托与入口行为

状态模式把每个状态变成一个对象，英雄持有当前状态，并把输入和更新委托给它：

```csharp
internal interface IHeroineState
{
    string Name { get; }
    void Enter(Heroine heroine);
    void Exit(Heroine heroine) { }
    IHeroineState? HandleInput(Heroine heroine, Input input);
    void Update(Heroine heroine) { }
}
```

状态返回下一个状态，英雄统一处理切换：

```csharp
var next = CurrentState.HandleInput(this, input);
if (next is not null && !ReferenceEquals(next, CurrentState))
{
    CurrentState.Exit(this);
    CurrentState = next;
    CurrentState.Enter(this);
}
```

这样 `Enter` 成为设置贴图、音效、速度的固定位置，`Exit` 则清理临时效果。新增状态时不必继续扩建英雄的中央 `switch`。

### 静态共享，还是每英雄一份？

没有字段的 `StandingState`、`JumpingState`、`DivingState` 可以共享静态实例。`DuckingState` 保存 `ChargeFrames`，若所有英雄共享它，甲乙的充能就会串在一起，所以每个英雄各有一份：

```csharp
public DuckingState Ducking { get; } = new();

public void Update(Heroine heroine)
{
    ChargeFrames++;
    if (ChargeFrames == 3)
        Console.WriteLine("超级炸弹已准备好");
}
```

运行 [2.状态对象-委托与入口行为](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/2.状态对象-委托与入口行为)，实测输出：

```text
  [甲] Enter Standing，贴图：站立
  [乙] Enter Standing，贴图：站立
两人共享 Standing 状态对象：True
错开一帧进入下蹲，分别充能：
  [甲] Enter Ducking，贴图：下蹲，充能归零
  [甲] 下蹲充能：1/3
  [乙] Enter Ducking，贴图：下蹲，充能归零
  [乙] 下蹲充能：1/3
  [甲] 下蹲充能：2/3
  [乙] 下蹲充能：2/3
  [甲] 下蹲充能：3/3
  [甲] 超级炸弹已准备好
充能帧数：甲=3，乙=2
  [乙] 下蹲充能：3/3
  [乙] 超级炸弹已准备好
两人各有 Ducking 实例：True
状态切换统一执行 Exit 与 Enter：
  [甲] Exit Ducking，停止充能
  [甲] Enter Standing，贴图：站立
  [甲] Enter Jumping，贴图：跳跃
  [甲] Enter Diving，贴图：速降
  [甲] Diving + PressB：忽略
甲最终状态：Diving
```

甲乙错开一帧，甲充到 3 时乙仍为 2，证明有数据的状态没有误共享。

这里也容易与策略模式、类型对象混淆：**状态模式**关注对象随时间改变行为，状态通常知道如何转移；**策略模式**关注替换算法，常由外部选择；**类型对象**关注一组对象共享某类配置或行为，不等于当前所处阶段。

在非 GC 语言中，状态切换还要决定旧状态何时释放。不要在旧状态的 `HandleInput` 尚未返回时贸然 `delete this`；通常先取得新状态、完成旧状态调用，再由拥有者安全销毁。C# 无需手动释放托管对象，但 `Exit` 中的非托管资源与事件注销仍要明确处理。

> 完整代码：[2.状态对象-委托与入口行为](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/2.状态对象-委托与入口行为)

---

## 3. 改进三：并发、分层与下推

基础状态机只有一个当前状态，但游戏角色经常同时处在多个维度：一边跳跃，一边持有武器。本章最后工程把三个扩展放在同一程序中实测。

### 并发状态机：避免状态组合爆炸

若动作有 3 种、装备有 2 种，合并成单状态会写出 `3×2=6` 种组合；拆成两台状态机，只维护 `3+2=5` 个状态。输入先由对应状态机消费，避免一次按键同时驱动两边。仍有少数交叉约束，例如某些动作禁止开火，这些规则需要单独协调，拆机并不会自动消灭它们。

### 分层状态机：把共同规则放到父状态

站立和跑步都允许按 B 跳跃、按 Down 下蹲。让它们继承 `OnGroundState`，共同规则只写一次：

```csharp
internal abstract class OnGroundState : LayeredState
{
    public override void Handle(LayeredHero heroine, LayeredInput input)
    {
        // B → Jumping，Down → Ducking。
    }
}
```

子类只重写差异，但也因此与父类产生继承耦合；父状态改动会影响全部子状态，层级不宜为了复用而无限制加深。

### 下推状态机：保存被中断的历史

普通 FSM 从跳跃切到开火后，不知道开火之前是什么。下推状态机在切换前把旧状态压栈，开火动画结束后弹栈：

```csharp
_history.Push(Current);
Change(new FiringPushState());
// 动画结束：
Change(_history.Pop());
```

运行 [3.扩展状态机-并发分层与下推](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/3.扩展状态机-并发分层与下推)，实测：

```text
一、并发状态机：动作与装备互不顶替
  合并要写 3×2=6 种组合；拆开只维护 3+2=5 个状态
  动作机：Standing + B → Jumping
  装备机消费 ToggleEquipment → Armed
  当前组合：Jumping + Armed
  动作机忽略 PressDown，装备仍为 Armed
二、分层状态机：Running 复用 OnGround 的输入规则
  当前分层状态：Running
  Running 没有重写 B，交给 OnGround → Jumping
  当前分层状态：Jumping
  当前分层状态：Running
  Running 没有重写 Down，交给 OnGround → Ducking
  当前分层状态：Ducking
三、下推状态机：开火结束后回到被中断的动作
  当前动作：Jumping
  Push Jumping，进入 Firing
  当前动作：Firing
  开火动画结束，Pop 历史状态
  当前动作：Jumping
  Pop 恢复了原跳跃对象：True
```

三种扩展分别解决不同问题：并发拆维度，分层复用共同转移，下推恢复历史。不要为了「状态机更高级」全部堆上；只有出现对应需求时才引入。

> 完整代码：[3.扩展状态机-并发分层与下推](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.状态模式/3.扩展状态机-并发分层与下推)

---

## 4. 小结

四个阶段不是四种互相替代的术语，而是逐步显式化结构：布尔字段隐藏状态，枚举把状态与转移写出来，状态对象把行为也封装进去，扩展状态机再处理多维、复用和历史。

状态机最适合规则有限、转移明确、需要可预测行为的场景，例如角色动作、简单 NPC、菜单与动画流程。如果 AI 需要大量优先级中断和复用，行为树通常更自然；如果需要根据目标搜索行动序列，规划系统更合适。状态机不是越复杂越好，它的价值恰恰是让有限规则保持可见。

最后记住三个检查点：当前状态是否真的互斥？有数据的状态是否按对象隔离？切换时的入口、出口与旧状态生命周期是否清楚？回答好这三句，比背下接口形状更重要。

完整可运行代码：[Teach-Game-Programming-Patterns / 6.状态模式](https://github.com/gupengzu/Teach-Game-Programming-Patterns/tree/main/6.%E7%8A%B6%E6%80%81%E6%A8%A1%E5%BC%8F)
