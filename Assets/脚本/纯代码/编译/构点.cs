using System;
using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 构点预算与成本（策划案 6.3 / 6.4 / 9.4）。
    ///
    /// 预算：B = R + 4E + D + 3C
    ///   R 稀有度基准　E 耗能　D 负面返还　C 卡组资源消耗点数
    ///   返还上限：D + 3C 不超过 ⌊2(R + 4E) / 3⌋
    /// 成本：Σ 每个效果节点 + 复杂度 + 词条实例
    ///   复杂度：从第三个效果节点起，每个额外节点 +2
    /// </summary>
    public static class 构点
    {
        public const int 每点耗能换四 = 4;
        public const int 每点伤害 = 3;
        public const int 每点护甲 = 4;
        public const int 每点治疗 = 5;
        public const int 每抽一张 = 8;
        public const int 每点负荷返还 = 4;
        public const int 每点资源返还 = 3;
        public const int 每个字段或前置 = 2;

        /// <summary>第三个效果节点起，每个额外节点收 2 构点复杂度。</summary>
        public const int 复杂度起算节点 = 3;
        public const int 每个额外节点 = 2;

        /// <summary>R + 4E。返还上限和预算都从它出发。</summary>
        public static int 基础额度(卡牌蓝本 卡)
            => 稀有度基准.取(卡.稀有度) + 每点耗能换四 * 卡.耗能;

        /// <summary>⌊2(R+4E)/3⌋。整数除法即向下取整，前提是非负数。</summary>
        public static int 返点上限(卡牌蓝本 卡) => 2 * 基础额度(卡) / 3;

        /// <summary>
        /// 实际到手的总返还，以及被砍掉多少。
        ///
        /// 上限是给 D + 3C 这个"和"封顶的，但超限时砍谁，策划案没写。
        /// 这里采取的规则：**先保证 3C，剩下的额度才给 D**。
        /// 理由是 C 对应卡组资源的真实消耗（前置成本，付不出就打不出来），
        /// 而 D 是负荷这种"先拿好处后付账"的返还，6.5 的返点滥用例也正是只截断 D。
        /// 这条口径需要策划确认，见档案"待确认口径"。
        /// </summary>
        public static int 实际返还(卡牌蓝本 卡, out int 被截断)
        {
            int 上限 = 返点上限(卡);
            int 资源声明 = 每点资源返还 * 卡.资源消耗点数;
            int 负荷声明 = 每点负荷返还 * 卡.负荷点数;

            int 资源到手 = Math.Min(资源声明, 上限);
            int 负荷到手 = Math.Min(负荷声明, 上限 - 资源到手);

            被截断 = 资源声明 + 负荷声明 - 资源到手 - 负荷到手;
            return 资源到手 + 负荷到手;
        }

        public static int 预算(卡牌蓝本 卡) => 基础额度(卡) + 实际返还(卡, out _);

        /// <summary>复杂度：前两个效果节点免费，第三个起每个 +2。</summary>
        public static int 复杂度成本(卡牌蓝本 卡)
        {
            int 节点数 = 卡.效果.Count;
            return 节点数 < 复杂度起算节点 ? 0 : (节点数 - 复杂度起算节点 + 1) * 每个额外节点;
        }

        /// <summary>单个节点的构点成本。临时卡按"1 + 该卡效果成本的一半，向上取整"。</summary>
        public static int 单节点成本(效果节点 节点)
        {
            switch (节点.类型)
            {
                case 效果类型.造成伤害: return 节点.点数 * 每点伤害;
                case 效果类型.获得护甲: return 节点.点数 * 每点护甲;
                case 效果类型.治疗: return 节点.点数 * 每点治疗;
                case 效果类型.抽牌: return 节点.点数 * 每抽一张;
                case 效果类型.字段触发: return 节点.点数 * 每个字段或前置;
                case 效果类型.前置条件: return 节点.点数 * 每个字段或前置;

                case 效果类型.生成临时卡:
                    if (节点.临时卡 == null) return 0;
                    // 向上取整：ceil(e/2) 用整数写法 (e+1)/2，避免浮点
                    return 节点.点数 * (1 + (总成本(节点.临时卡) + 1) / 2);

                default: return 0;
            }
        }

        /// <summary>词条实例成本：按底层模板计价，且只看模板与参数，不看玩家起的名字。</summary>
        public static int 词条成本(卡牌蓝本 卡)
        {
            int 合计 = 0;
            for (int i = 0; i < 卡.词条.Count; i++)
            {
                string 标识 = 卡.词条[i].模板标识;
                // 未注册模板不在这里报错：那是结构问题，由 编译器 查出来后直接拒绝，算钱没有意义
                if (词条模板表.已注册(标识)) 合计 += 词条模板表.取基础成本(标识);
            }
            return 合计;
        }

        /// <summary>整张卡的成本（效果 + 复杂度 + 词条实例）。临时卡也走这一条。</summary>
        public static int 总成本(卡牌蓝本 卡)
        {
            int 合计 = 复杂度成本(卡) + 词条成本(卡);
            for (int i = 0; i < 卡.效果.Count; i++) 合计 += 单节点成本(卡.效果[i]);
            return 合计;
        }

        /// <summary>逐节点的成本明细，给人核对用。数字对不上时，靠它定位是哪一项。</summary>
        public static IReadOnlyList<string> 成本明细(卡牌蓝本 卡)
        {
            var 明细 = new List<string>();

            for (int i = 0; i < 卡.效果.Count; i++)
            {
                效果节点 节点 = 卡.效果[i];
                明细.Add($"{节点.ToString()} = {单节点成本(节点)}");
            }

            int 复杂度 = 复杂度成本(卡);
            if (复杂度 > 0)
                明细.Add($"复杂度（{卡.效果.Count} 个效果节点，第 {复杂度起算节点} 个起每个 +{每个额外节点}）= {复杂度}");

            for (int i = 0; i < 卡.词条.Count; i++)
            {
                词条实例 条 = 卡.词条[i];
                int 价 = 词条模板表.已注册(条.模板标识) ? 词条模板表.取基础成本(条.模板标识) : 0;
                明细.Add($"词条 {条.ToString()} = {价}");
            }

            return 明细.AsReadOnly();
        }
    }
}
