namespace 海市.核心
{
    /// <summary>玩家能下达的指令。第 12 周加入「行动推进 N 秒」，因为能量按时间恢复。</summary>
    public enum 命令类型
    {
        提交确认,
        取消确认,
        结束战斗,

        /// <summary>行动阶段推进若干秒。秒数是输入的一部分，不是从系统时钟读来的。</summary>
        推进时间,

        /// <summary>打出一张手牌。只记下标，卡是什么由卡组 + 种子决定。</summary>
        出牌,
    }

    /// <summary>
    /// 一条玩家指令，也是重放日志里唯一需要保存的东西之一（另一个是随机种子）。
    ///
    /// 为什么连版本号一起存：这里记的是"玩家当时看到的版本"，不是服务端当下的版本。
    /// 少了这一位，重放时就无法复现"这条指令当时被判为版本过期"——而那条拒绝本身也是
    /// 需要被复现的结果。存结果不存输入，等于把答案抄进日志，重放就变成了放录像。
    /// </summary>
    public readonly struct 战斗命令
    {
        public 命令类型 类型 { get; }
        public 玩家位 玩家 { get; }
        public int 玩家看到的版本 { get; }

        /// <summary>仅「推进时间」使用。秒数必须进日志，否则重放时无从得知推进了多久。</summary>
        public int 秒数 { get; }

        /// <summary>仅「出牌」使用。记的是手牌下标，不是卡名——同名卡可能有三张。</summary>
        public int 手牌下标 { get; }

        public 战斗命令(命令类型 类型, 玩家位 玩家, int 玩家看到的版本 = 0, int 秒数 = 0, int 手牌下标 = -1)
        {
            this.类型 = 类型;
            this.玩家 = 玩家;
            this.玩家看到的版本 = 玩家看到的版本;
            this.秒数 = 秒数;
            this.手牌下标 = 手牌下标;
        }

        public override string ToString()
        {
            switch (类型)
            {
                case 命令类型.推进时间: return $"{类型} {玩家} {秒数}秒";
                case 命令类型.出牌: return $"{类型} {玩家} 手牌{手牌下标}";
                default: return $"{类型} {玩家} 版本{玩家看到的版本}";
            }
        }
    }
}
