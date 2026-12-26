using System.Text;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== 0. 改进前：主循环硬编码行为 ===");
new Game().Run(6);
Console.WriteLine("主循环中的实体状态字段：4 个；新增实体仍需回来修改 Game。");

internal sealed class Game
{
    // 骷髅的位置与方向、两座雕像的计时器都挤在主循环类里。
    private double _skeletonX;
    private bool _patrollingLeft;
    private int _leftStatueFrames;
    private int _rightStatueFrames;

    public void Run(int frameCount)
    {
        for (var frame = 1; frame <= frameCount; frame++)
        {
            Console.WriteLine($"\n第 {frame} 帧：处理女武神输入");
            UpdateSkeleton();
            var left = UpdateLeftStatue();
            var right = UpdateRightStatue();
            Console.WriteLine($"渲染：骷髅 x={_skeletonX} | 左雕像 {left} | 右雕像 {right}");
        }
    }

    private void UpdateSkeleton()
    {
        if (_patrollingLeft)
        {
            _skeletonX--;
            if (_skeletonX <= 0) _patrollingLeft = false;
        }
        else
        {
            _skeletonX++;
            if (_skeletonX >= 3) _patrollingLeft = true;
        }
    }

    private string UpdateLeftStatue()
    {
        _leftStatueFrames++;
        if (_leftStatueFrames != 3) return $"蓄力 {_leftStatueFrames}/3";
        _leftStatueFrames = 0;
        return "发射闪电";
    }

    private string UpdateRightStatue()
    {
        _rightStatueFrames++;
        if (_rightStatueFrames != 2) return $"蓄力 {_rightStatueFrames}/2";
        _rightStatueFrames = 0;
        return "发射闪电";
    }
}
