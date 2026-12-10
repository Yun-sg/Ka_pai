using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 编译器：先查结构，再算预算和成本，最后判超支。
    ///
    /// 顺序不能反——结构不合法时算出来的预算没有意义，而且会让人误以为"只要再省一点就能过"。
    /// 策划案 7.5 的边界（禁止组合规则、循环检测、同源深度 8、64 子事件、资源净消耗）
    /// 属于词条与规则图层，本文件只做构点与 P0 效果这一层的检查。
    /// </summary>
    public static class 编译器
    {
        public static 编译结果 检查(卡牌蓝本 卡)
        {
            if (卡 == null)
                return 拒绝(编译结论.结构违规, "蓝本为空");

            string 违规 = 查结构(卡);
            if (违规 != null)
                return 拒绝(编译结论.结构违规, 违规);

            int 被截断;
            int 预算 = 构点.基础额度(卡) + 构点.实际返还(卡, out 被截断);
            int 成本 = 构点.总成本(卡);
            IReadOnlyList<string> 明细 = 构点.成本明细(卡);

            if (成本 > 预算)
                return new 编译结果(编译结论.超支,
                    $"成本 {成本} 超出预算 {预算}，超支 {成本 - 预算}", 预算, 成本, 被截断, 明细);

            return new 编译结果(编译结论.通过,
                被截断 > 0 ? $"通过；返还被上限截断 {被截断} 点" : "通过", 预算, 成本, 被截断, 明细);
        }

        /// <summary>返回第一条违规说明；全部合法返回 null。</summary>
        private static string 查结构(卡牌蓝本 卡)
        {
            if (卡.耗能 < 0) return "耗能不能为负";
            if (卡.负荷点数 < 0) return "负荷不能为负";
            if (卡.资源消耗点数 < 0) return "资源消耗不能为负";

            for (int i = 0; i < 卡.效果.Count; i++)
            {
                效果节点 节点 = 卡.效果[i];

                if (节点.点数 <= 0)
                    return $"第 {i + 1} 个效果节点的点数为 {节点.点数}，必须是正整数";

                if (节点.类型 != 效果类型.生成临时卡) continue;

                if (节点.临时卡 == null)
                    return $"第 {i + 1} 个节点是生成临时卡，但没有给出临时卡内容";

                // 6.4：临时卡轮末消失，不能再生成卡——否则一张牌的构点可以无限递归下去
                string 嵌套 = 查有没有嵌套生成(节点.临时卡);
                if (嵌套 != null) return $"第 {i + 1} 个节点的临时卡「{节点.临时卡.名称}」{嵌套}";
            }

            return null;
        }

        private static string 查有没有嵌套生成(卡牌蓝本 卡)
        {
            for (int i = 0; i < 卡.效果.Count; i++)
            {
                if (卡.效果[i].类型 == 效果类型.生成临时卡)
                    return "又生成了临时卡，临时卡不能再生成卡";
            }
            return null;
        }

        private static 编译结果 拒绝(编译结论 结论, string 说明)
            => new 编译结果(结论, 说明, 0, 0, 0, new List<string>().AsReadOnly());
    }
}
