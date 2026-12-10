using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 临时卡区。5.1：临时卡**不占手牌上限**，并且"轮末消失"（9.5 第 4 条最后一步）。
    ///
    /// 为什么不直接塞进手牌：手牌上限 10 是"防止无限囤积"的护栏，
    /// 临时卡一旦进去就能靠反复生成把 10 格填满——一条卡把对面的手牌上限打通了。
    /// 单独一个区，上限才管得住。
    /// </summary>
    public sealed class 临时卡区 : 卡牌区
    {
        /// <summary>
        /// 上限 4 是占位默认值：策划案没写临时卡区能堆几张。
        /// 定这个数只为"生成效果不会无限膨胀"，不设上限就等于允许一张卡把牌堆搬到场上。
        /// 已记进档案待裁。
        /// </summary>
        public const int 上限 = 4;

        private readonly List<卡牌实例> 牌 = new List<卡牌实例>();

        public int 数量 => 牌.Count;

        public bool 已满 => 牌.Count >= 上限;

        public IReadOnlyList<卡牌实例> 全部 => 牌.AsReadOnly();

        public 卡牌实例 取(int 下标) => 下标 >= 0 && 下标 < 牌.Count ? 牌[下标] : default;

        /// <summary>满了返回 false，调用方把这张临时卡直接丢掉——临时卡本来就不会回牌堆。</summary>
        public bool 加入(卡牌实例 卡)
        {
            if (已满) return false;
            牌.Add(卡);
            return true;
        }

        public 卡牌实例 移除(int 下标)
        {
            if (下标 < 0 || 下标 >= 牌.Count) return default;
            卡牌实例 卡 = 牌[下标];
            牌.RemoveAt(下标);
            return 卡;
        }

        public int 清空()
        {
            int 张数 = 牌.Count;
            牌.Clear();
            return 张数;
        }
    }
}
