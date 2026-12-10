using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 一边打一边记。它包着真正的 回合状态机，玩家怎么操作它就怎么记，
    /// 记下来的是"指令 + 玩家当时看到的版本"，不是一个结果快照。
    ///
    /// 被拒绝的指令也照样记。拒绝本身就是要复现的行为——
    /// 如果只记成功的操作，重放就永远顺利，也就永远发现不了"某个版本判断写反了"。
    /// </summary>
    public sealed class 战斗录制
    {
        private readonly 回合状态机 机 = new 回合状态机();
        private readonly List<战斗命令> 命令 = new List<战斗命令>();

        public ulong 种子 { get; }

        public int 轮次 => 机.轮次;
        public 回合阶段 阶段 => 机.阶段;
        public int 已确认人数 => 机.已确认人数;
        public int 当前版本 => 机.当前版本;
        public IReadOnlyList<string> 事件 => 机.事件;

        public 战斗录制(ulong 种子)
        {
            this.种子 = 种子;
        }

        public void 开局() => 机.开局(种子);

        public 确认结果 提交确认(玩家位 玩家)
        {
            int 版本 = 机.当前版本; // 玩家看到的就是这一版，和灰盒里的顺序一致
            确认结果 结果 = 机.提交确认(玩家, 版本);
            命令.Add(new 战斗命令(命令类型.提交确认, 玩家, 版本));
            return 结果;
        }

        public 确认结果 取消确认(玩家位 玩家)
        {
            int 版本 = 机.当前版本;
            确认结果 结果 = 机.取消确认(玩家, 版本);
            命令.Add(new 战斗命令(命令类型.取消确认, 玩家, 版本));
            return 结果;
        }

        public void 结束战斗(玩家位 胜者)
        {
            机.结束战斗(胜者); // 已终局时它自己会忽略，但仍然记一条，保证回放时行为一致
            命令.Add(new 战斗命令(命令类型.结束战斗, 胜者));
        }

        /// <summary>封存当前这场输入。之后继续打不影响已取出的那份。</summary>
        public 战斗输入 取输入() => new 战斗输入(种子, 命令);
    }
}
