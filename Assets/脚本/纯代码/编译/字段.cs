using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 字段：代表构筑身份的不可变标签（8.1 / 8.2）。
    /// 【射击】和【白虎】【青龙】【玄武】都只回答"这张卡是什么"，不描述行为、武器、目标或数值。
    /// 字段零行为是一个硬契约——增删字段，卡牌的构点与效果节点必须一字不变。
    /// </summary>
    public readonly struct 字段标记
    {
        public string 标识 { get; }

        /// <summary>是否玩家自创字段。P0 每卡最多一个。</summary>
        public bool 自创 { get; }

        public 字段标记(string 标识, bool 自创 = false)
        {
            this.标识 = 标识;
            this.自创 = 自创;
        }

        public override string ToString() => 标识;
    }

    /// <summary>
    /// 字段登记表：只有已认证的标签可以参与编译（8.2）。
    /// 表里这些是设计方向示例，不是预组清单，也不随新手预组发放。
    /// </summary>
    public static class 字段登记
    {
        public const int 每卡最多字段 = 3;
        public const int 每卡最多自创字段 = 1;

        private static readonly HashSet<string> 已认证 = new HashSet<string>
        {
            "射击", "防护", "白虎", "青龙", "玄武", "雨水", "机械", "联合", "霓雨",
        };

        public static bool 是认证标签(string 标识)
            => !string.IsNullOrEmpty(标识) && 已认证.Contains(标识);
    }
}
