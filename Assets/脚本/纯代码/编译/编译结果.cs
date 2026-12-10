using System.Collections.Generic;

namespace 海市.核心
{
    public enum 编译结论
    {
        通过,
        超支,
        结构违规,

        /// <summary>7.5 的编译安全边界：循环、超深、子事件超限、资源净消耗、引用未解析。</summary>
        规则图不安全,
    }

    /// <summary>
    /// 一次编译的结论。拒绝时必须说清楚"卡在哪一条"，
    /// 因为策划案 15.1 要求超支、循环、越权、伪造都必须被拒，而不是被静默放过。
    /// </summary>
    public sealed class 编译结果
    {
        public 编译结论 结论 { get; }
        public string 说明 { get; }

        public int 预算 { get; }
        public int 成本 { get; }

        /// <summary>返还被上限砍掉多少。不为 0 说明这张卡申报的负荷/资源超出了额度。</summary>
        public int 被截断返点 { get; }

        public IReadOnlyList<string> 明细 { get; }

        public int 超支额 => 成本 > 预算 ? 成本 - 预算 : 0;

        public bool 通过 => 结论 == 编译结论.通过;

        public 编译结果(编译结论 结论, string 说明, int 预算, int 成本, int 被截断返点,
                        IReadOnlyList<string> 明细)
        {
            this.结论 = 结论;
            this.说明 = 说明;
            this.预算 = 预算;
            this.成本 = 成本;
            this.被截断返点 = 被截断返点;
            this.明细 = 明细 ?? new List<string>().AsReadOnly();
        }

        public override string ToString()
            => $"{结论}｜预算 {预算} 成本 {成本} 超支 {超支额}｜{说明}";
    }
}
