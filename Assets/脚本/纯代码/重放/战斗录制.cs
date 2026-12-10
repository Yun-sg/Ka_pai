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
        private readonly IReadOnlyList<卡牌蓝本> 卡组;

        public ulong 种子 { get; }

        public int 轮次 => 机.轮次;
        public 回合阶段 阶段 => 机.阶段;
        public int 已确认人数 => 机.已确认人数;
        public int 当前版本 => 机.当前版本;
        public IReadOnlyList<string> 事件 => 机.事件;

        public 手牌 甲手牌 => 机.甲手牌;
        public 手牌 乙手牌 => 机.乙手牌;
        public 战斗数值 甲数值 => 机.甲数值;
        public 战斗数值 乙数值 => 机.乙数值;

        public 战斗录制(ulong 种子, IReadOnlyList<卡牌蓝本> 卡组 = null)
        {
            this.种子 = 种子;
            this.卡组 = 卡组;
        }

        public void 开局() => 机.开局(种子, 卡组);

        /// <summary>出牌。下标一定进日志：手牌里可能有三张同名卡，只有下标能说清是哪一张。</summary>
        public 出牌结果 出牌(玩家位 玩家, int 手牌下标)
        {
            出牌结果 结果 = 机.出牌(玩家, 手牌下标);
            命令.Add(new 战斗命令(命令类型.出牌, 玩家, 手牌下标: 手牌下标));
            return 结果;
        }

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

        /// <summary>
        /// 推进时间。秒数一定进日志——它不是"现场的时间"，而是这一场的一个输入。
        /// 被阶段拒绝的推进也照样记，理由和确认一样：拒绝本身要能复现。
        /// </summary>
        public 推进结果 推进时间(玩家位 发起方, int 秒)
        {
            推进结果 结果 = 机.推进时间(发起方, 秒);
            命令.Add(new 战斗命令(命令类型.推进时间, 发起方, 秒数: 秒));
            return 结果;
        }

        /// <summary>封存当前这场输入。之后继续打不影响已取出的那份。</summary>
        public 战斗输入 取输入() => new 战斗输入(种子, 命令, 卡组);
    }
}
