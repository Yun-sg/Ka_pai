using System;
using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>P0 允许的效果种类（6.4 表）。未在表内的，一律不许进规则图。</summary>
    public enum 效果类型
    {
        造成伤害,
        获得护甲,
        治疗,
        抽牌,
        生成临时卡,
        字段触发,
        前置条件,
    }

    /// <summary>
    /// 规则图上的一个效果节点。节点是计价的单位，不是执行逻辑——
    /// 第 7–9 周只需算清"这张卡花多少构点"，真跑起来要等第 13 周的行为运行器。
    /// </summary>
    public readonly struct 效果节点
    {
        public 效果类型 类型 { get; }

        /// <summary>伤害/护甲/治疗的点数，抽牌与生成临时卡的张数，字段与前条件的个数。</summary>
        public int 点数 { get; }

        /// <summary>仅"生成临时卡"时有效，指向被生成的那张卡；其余情况为 null。</summary>
        public 卡牌蓝本 临时卡 { get; }

        /// <summary>
        /// 仅"生成临时卡"时有效的另一条通路：按名字引用卡池里的卡，编译时才换成真蓝本。
        /// 有了它，规则图才可能出现"甲生成乙、乙又生成甲"这种环——不内嵌就没法表达，也就测不到环检测。
        /// </summary>
        public string 引用卡名 { get; }

        /// <summary>
        /// 仅"字段触发"节点使用：按字段数牌，给同卡其它效果加值。
        /// 字段本身零行为，是这里在查它，不是它在触发。
        /// </summary>
        public 字段检索 检索 { get; }

        /// <summary>仅"前置条件"节点使用：出牌前必须成立的那一条，不成立就打不出去。</summary>
        public 前置条件 条件 { get; }

        public 效果节点(效果类型 类型, int 点数, 卡牌蓝本 临时卡 = null, string 引用卡名 = null,
                        字段检索 检索 = default, 前置条件 条件 = default)
        {
            this.类型 = 类型;
            this.点数 = 点数;
            this.临时卡 = 临时卡;
            this.引用卡名 = 引用卡名;
            this.检索 = 检索;
            this.条件 = 条件;
        }

        /// <summary>把名字引用换成真卡。已经内嵌、或没有引用名时原样返回。</summary>
        public 效果节点 解析(Func<string, 卡牌蓝本> 解析器)
        {
            if (临时卡 != null || string.IsNullOrEmpty(引用卡名) || 解析器 == null) return this;
            return new 效果节点(类型, 点数, 解析器(引用卡名), 引用卡名, 检索, 条件);
        }

        public override string ToString()
            => 临时卡 != null ? $"{类型}×{点数}（{临时卡.名称}）"
             : !string.IsNullOrEmpty(引用卡名) ? $"{类型}×{点数}（引用 {引用卡名}）"
             : 检索.有效 ? $"{检索}（构点按字段触发计价）"
             : 类型 == 效果类型.前置条件 && 条件.有效 ? $"前置条件 {条件}"
             : $"{类型}×{点数}";
    }

    /// <summary>
    /// 一张卡的蓝本：稀有度、耗能、负荷、资源消耗、效果节点。
    /// 名称只用来给人看，不参与任何计算与指纹——策划案 7.5 要求"规则指纹忽略名称、图标与作者"。
    /// </summary>
    public sealed class 卡牌蓝本
    {
        public string 名称 { get; }
        public 稀有度 稀有度 { get; }

        /// <summary>耗能 E。每点换 4 构点。</summary>
        public int 耗能 { get; }

        /// <summary>负荷点数。每点返还 4 构点，受总返点上限约束。</summary>
        public int 负荷点数 { get; }

        /// <summary>消耗的卡组资源点数 C。每点换 3 构点。</summary>
        public int 资源消耗点数 { get; }

        public IReadOnlyList<效果节点> 效果 { get; }

        /// <summary>挂载的词条实例。词条只改底层规则点，不承载效果——效果必须在 效果 里单独付费。</summary>
        public IReadOnlyList<词条实例> 词条 { get; }

        /// <summary>构筑身份标签。零行为：增删它，构点与效果节点不变。</summary>
        public IReadOnlyList<字段标记> 字段 { get; }

        /// <summary>消耗或产出的卡组资源类型。与 资源消耗点数 配合：有消耗就必须指明是哪种资源。</summary>
        public 卡组资源 资源 { get; }

        public 卡牌蓝本(string 名称, 稀有度 稀有度, int 耗能, IEnumerable<效果节点> 效果,
                        int 负荷点数 = 0, int 资源消耗点数 = 0,
                        IEnumerable<词条实例> 词条 = null, IEnumerable<字段标记> 字段 = null,
                        卡组资源 资源 = 卡组资源.无)
        {
            this.名称 = 名称;
            this.稀有度 = 稀有度;
            this.耗能 = 耗能;
            this.负荷点数 = 负荷点数;
            this.资源消耗点数 = 资源消耗点数;
            this.资源 = 资源;

            var 效果副本 = new List<效果节点>();
            if (效果 != null) 效果副本.AddRange(效果);
            this.效果 = 效果副本.AsReadOnly();

            var 词条副本 = new List<词条实例>();
            if (词条 != null) 词条副本.AddRange(词条);
            this.词条 = 词条副本.AsReadOnly();

            var 字段副本 = new List<字段标记>();
            if (字段 != null) 字段副本.AddRange(字段);
            this.字段 = 字段副本.AsReadOnly();
        }

        /// <summary>
        /// 把图里所有"按名字引用"的临时卡换成真蓝本，返回一张可用于算钱的卡。
        /// 没有引用时原样返回自己，不复制——复制会让指纹和引用比较都变味。
        /// </summary>
        public 卡牌蓝本 解析引用(Func<string, 卡牌蓝本> 解析器)
        {
            if (解析器 == null) return this;

            bool 有引用 = false;
            for (int i = 0; i < 效果.Count; i++)
                if (效果[i].临时卡 == null && !string.IsNullOrEmpty(效果[i].引用卡名)) { 有引用 = true; break; }

            if (!有引用) return this;

            var 新效果 = new List<效果节点>(效果.Count);
            for (int i = 0; i < 效果.Count; i++) 新效果.Add(效果[i].解析(解析器));

            return new 卡牌蓝本(名称, 稀有度, 耗能, 新效果, 负荷点数, 资源消耗点数, 词条, 字段, 资源);
        }
    }
}
