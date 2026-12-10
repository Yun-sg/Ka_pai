namespace 海市.核心
{
    /// <summary>
    /// 手牌里的一张具体卡。蓝本是"这张卡是什么"，实例是"这是第几张"。
    ///
    /// 分开的理由：同一张蓝本在一副牌里可以出现三张，它们的效果完全相同、身份不同。
    /// 出牌指令必须能区分"我要打第几张"——不然一张卡打出去，另一张同名的还在手上，
    /// 日志里分不清是谁被消耗掉了，回放时也就对不上手牌。
    /// </summary>
    public readonly struct 卡牌实例
    {
        public 卡牌蓝本 蓝本 { get; }

        /// <summary>本场内的唯一编号，从 1 开始按进入手牌的顺序分配。</summary>
        public int 实例号 { get; }

        public 卡牌实例(卡牌蓝本 蓝本, int 实例号)
        {
            this.蓝本 = 蓝本;
            this.实例号 = 实例号;
        }

        public string 名称 => 蓝本 == null ? "空" : 蓝本.名称;

        public override string ToString() => $"{名称}#{实例号}";
    }
}
