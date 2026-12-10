namespace 海市.核心
{
    /// <summary>
    /// 前置条件能查什么。**内容后续再定**（本人 12-11："前置条件包含各个内容，这个后续一同设置"），
    /// 所以这里只摆出通用维度，不预设哪种组合是合法的卡。
    /// 加一条新的查询维度，只动这个枚举与 回合状态机.取值 两处。
    /// </summary>
    public enum 条件类型
    {
        手牌张数,
        牌堆张数,
        弃牌堆张数,
        消耗堆张数,
        本回合已出张数,
        本场已出张数,
        能量,
        生命,
        护甲,
        资源,
    }

    public enum 比较
    {
        至少,
        至多,
        等于,
    }

    /// <summary>
    /// 一条前置条件。语义是"出牌前必须成立，不成立就打不出去"——
    /// 注意是**打不出去**，不是"打出去但效果落空"：检查排在支付之前，条件不够连能量都不扣。
    /// </summary>
    public readonly struct 前置条件
    {
        public 条件类型 类型 { get; }
        public 比较 比较 { get; }
        public int 数值 { get; }

        public 前置条件(条件类型 类型, 比较 比较, int 数值)
        {
            this.类型 = 类型;
            this.比较 = 比较;
            this.数值 = 数值;
        }

        /// <summary>没填条件的前置条件不是"永远成立"，而是"这条还没接上"。</summary>
        public bool 有效 => 数值 > 0;

        public bool 成立(int 实际)
        {
            switch (比较)
            {
                case 比较.至少: return 实际 >= 数值;
                case 比较.至多: return 实际 <= 数值;
                case 比较.等于: return 实际 == 数值;
                default: return false;
            }
        }

        public override string ToString()
        {
            string 符 = 比较 == 比较.至少 ? "≥" : 比较 == 比较.至多 ? "≤" : "=";
            return $"{类型}{符}{数值}";
        }
    }
}
