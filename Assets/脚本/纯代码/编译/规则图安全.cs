using System;
using System.Collections.Generic;
using System.Text;

namespace 海市.核心
{
    public enum 安全结论
    {
        通过,
        循环,
        超深,
        子事件过多,
        资源净消耗违规,
        引用未解析,
    }

    /// <summary>
    /// 一次规则图安全审查的结论。和 编译结果 分开，是因为这两件事会分别演进：
    /// 构点管"值不值这个价"，安全管"跑起来会不会炸"。一张卡可以又便宜又危险。
    /// </summary>
    public readonly struct 安全检查结果
    {
        public 安全结论 结论 { get; }
        public string 说明 { get; }

        /// <summary>从根卡算起的最长生成链层数，根为 1。</summary>
        public int 最大深度 { get; }

        /// <summary>整张图展开后的效果节点总数（同一张临时卡被两条路径引用时各计一次）。</summary>
        public int 子事件数 { get; }

        /// <summary>链上**临时卡**消耗的资源合计。根卡自己的申报不算，它由玩家打出时支付。</summary>
        public int 净资源消耗 { get; }

        public bool 通过 => 结论 == 安全结论.通过;

        public 安全检查结果(安全结论 结论, string 说明, int 最大深度, int 子事件数, int 净资源消耗)
        {
            this.结论 = 结论;
            this.说明 = 说明;
            this.最大深度 = 最大深度;
            this.子事件数 = 子事件数;
            this.净资源消耗 = 净资源消耗;
        }

        public override string ToString()
            => 通过
                ? $"{结论}｜深度 {最大深度} 子事件 {子事件数} 净资源 {净资源消耗}"
                : $"{结论}｜{说明}";
    }

    /// <summary>
    /// 编译安全边界（7.5）：循环检测、同源深度 8、64 子事件、资源净消耗。
    ///
    /// 这四条**必须在规则图层执行**，不能挂在卡这一层。7.5 明说"这些安全规则不能被词条继承绕过"，
    /// 意思是：哪怕一张卡的词条完全合法、构点也算得漂亮，只要它展开后的图有环或者爆深度，就得拒。
    /// 所以它查的是"把临时卡一层层展开之后"的那张图，而不是蓝本自己的效果列表。
    ///
    /// 为什么要在算钱之前查：构点.总成本 会递归进临时卡。图里有环的话，
    /// 递归就永远走不到底——先算钱会直接栈溢出，而不是给出一条清楚的拒绝理由。
    /// </summary>
    public static class 规则图安全
    {
        /// <summary>同源深度上限（7.5）。根卡算第 1 层。</summary>
        public const int 同源深度上限 = 8;

        /// <summary>单次展开的子事件上限（7.5）。</summary>
        public const int 子事件上限 = 64;

        /// <summary>
        /// 审查一张卡展开后的规则图。
        /// <paramref name="解析"/> 用于把"按名字引用"的临时卡换成真实蓝本（卡池查找）。
        /// 传 null 表示这张图只允许内嵌临时卡，出现名字引用就判为引用未解析。
        /// </summary>
        public static 安全检查结果 检查(卡牌蓝本 根, Func<string, 卡牌蓝本> 解析 = null)
        {
            if (根 == null)
                return new 安全检查结果(安全结论.引用未解析, "蓝本为空", 0, 0, 0);

            var 遍历 = new 图遍历(解析);
            遍历.走(根);

            if (遍历.结论 != 安全结论.通过)
                return new 安全检查结果(遍历.结论, 遍历.错误, 遍历.最大深度, 遍历.子事件, 0);

            // 资源净消耗：临时卡不承担资源支付。
            // 6.4 里临时卡轮末就消失、没有独立的出牌时机，所以它没有"付账"的那一刻；
            // 让临时卡去消耗重水/庚金，等于一次打出偷偷多扣了玩家的资源，而构点还按 C 给了返还。
            // 因此净消耗只统计根卡之外的那一层，不为 0 就拒。
            if (遍历.资源合计 > 0)
                return new 安全检查结果(安全结论.资源净消耗违规,
                    $"临时卡消耗了 {遍历.资源合计} 点卡组资源，净消耗不为 0。临时卡轮末即消失、没有独立出牌时机，" +
                    "资源只能由玩家实际打出的那张卡申报",
                    遍历.最大深度, 遍历.子事件, 遍历.资源合计);

            return new 安全检查结果(安全结论.通过,
                $"规则图安全：深度 {遍历.最大深度} / 子事件 {遍历.子事件} / 净资源消耗 {遍历.资源合计}",
                遍历.最大深度, 遍历.子事件, 遍历.资源合计);
        }

        private sealed class 图遍历
        {
            private readonly Func<string, 卡牌蓝本> 解析;
            private readonly List<卡牌蓝本> 路径 = new List<卡牌蓝本>();

            public 安全结论 结论 = 安全结论.通过;
            public string 错误;
            public int 最大深度;
            public int 子事件;
            public int 资源合计;

            public 图遍历(Func<string, 卡牌蓝本> 解析) { this.解析 = 解析; }

            public void 走(卡牌蓝本 卡)
            {
                if (结论 != 安全结论.通过) return;
                if (卡 == null)
                {
                    结论 = 安全结论.引用未解析;
                    错误 = "规则图里出现了空卡";
                    return;
                }

                // 环检测用**对象同一性**，不用名字：两张不同的卡可以同名（名字不进指纹），
                // 同名却不是同一个对象就不是环；同一个对象再次出现在本路径上才是。
                for (int i = 0; i < 路径.Count; i++)
                {
                    if (!ReferenceEquals(路径[i], 卡)) continue;

                    结论 = 安全结论.循环;
                    错误 = $"规则图出现循环：{链文本(卡)}。循环展开永不终止，编译期直接拒绝";
                    return;
                }

                路径.Add(卡);
                int 深度 = 路径.Count;
                if (深度 > 最大深度) 最大深度 = 深度;

                if (深度 > 同源深度上限)
                {
                    结论 = 安全结论.超深;
                    错误 = $"同源深度 {深度} 超过上限 {同源深度上限}：{链文本(null)}";
                    路径.RemoveAt(路径.Count - 1);
                    return;
                }

                子事件 += 卡.效果.Count;
                if (子事件 > 子事件上限)
                {
                    结论 = 安全结论.子事件过多;
                    错误 = $"展开后子事件 {子事件} 条，超过上限 {子事件上限}：{链文本(null)}";
                    路径.RemoveAt(路径.Count - 1);
                    return;
                }

                资源合计 += 路径.Count > 1 ? 卡.资源消耗点数 : 0;

                for (int i = 0; i < 卡.效果.Count; i++)
                {
                    效果节点 节点 = 卡.效果[i];
                    if (节点.类型 != 效果类型.生成临时卡) continue;

                    卡牌蓝本 子 = 节点.临时卡;
                    if (子 == null && !string.IsNullOrEmpty(节点.引用卡名) && 解析 != null)
                        子 = 解析(节点.引用卡名);

                    if (子 == null)
                    {
                        结论 = 安全结论.引用未解析;
                        错误 = string.IsNullOrEmpty(节点.引用卡名)
                            ? $"第 {i + 1} 个节点是生成临时卡，但没有给出卡片内容"
                            : $"第 {i + 1} 个节点引用了「{节点.引用卡名}」，但卡池里找不到它";
                        路径.RemoveAt(路径.Count - 1);
                        return;
                    }

                    走(子);
                    if (结论 != 安全结论.通过)
                    {
                        路径.RemoveAt(路径.Count - 1);
                        return;
                    }
                }

                路径.RemoveAt(路径.Count - 1);
            }

            /// <summary>把当前路径拼成「甲 → 乙 → 甲」这种能直接读的链。</summary>
            private string 链文本(卡牌蓝本 收尾)
            {
                var 文本 = new StringBuilder();
                for (int i = 0; i < 路径.Count; i++)
                {
                    if (i > 0) 文本.Append(" → ");
                    文本.Append(路径[i].名称);
                }
                if (收尾 != null)
                {
                    if (路径.Count > 0) 文本.Append(" → ");
                    文本.Append(收尾.名称);
                }
                return 文本.ToString();
            }
        }
    }
}
