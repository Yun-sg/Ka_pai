namespace 海市.核心
{
    /// <summary>
    /// 卡组核心资源（9.3）。重水属玄武、庚金属白虎。
    /// 关键边界：资源自带的基础效果是**资源本身的规则**，不是【玄武】或【白虎】**字段**的效果。
    /// 字段只说明这张卡属于哪个方向，资源才是那个会结算的东西。
    /// </summary>
    public enum 卡组资源
    {
        无,
        重水,
        庚金,
    }

    public static class 资源规则
    {
        /// <summary>适配字段。只用于校验与展示，不参与构点计算。</summary>
        public static string 适配字段(卡组资源 资源)
        {
            switch (资源)
            {
                case 卡组资源.重水: return "玄武";
                case 卡组资源.庚金: return "白虎";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// 自带基础效果（9.3 原文摘要）。第 9 周后半才会真正结算，
        /// 现在留成文本，是为了让"资源 ≠ 字段"这件事在模型里就有位置。
        /// </summary>
        public static string 自带效果(卡组资源 资源)
        {
            switch (资源)
            {
                case 卡组资源.重水:
                    return "每轮一次，行动阶段消耗 2 点重水，回复 4 点生命或获得 4 点护甲；确认结束后不能使用";
                case 卡组资源.庚金:
                    return "每持有 1 点庚金，暴击率 +1 个百分点，最多 +10；也可支付以换取穿透、连击或爆发";
                default:
                    return string.Empty;
            }
        }
    }
}
