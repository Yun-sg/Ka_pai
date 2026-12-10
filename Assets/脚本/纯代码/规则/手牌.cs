using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 一方的手牌。上限 10（5.1），满了就不再进牌。
    ///
    /// "满了停止抽牌，而不是弃掉新牌"是刻意的：5.1 的原话是"达到上限后停止抽牌，防止无限囤积"。
    /// 抽到却不给，等于让玩家白抽一次、还消耗了随机源；直接停在门口，
    /// 随机源的消耗位置才是可预测的，重放才对得上。
    ///
    /// 临时卡不占这个上限（5.1），所以它走 临时卡区，不走这个类。
    /// 两者都实现 卡牌区，出牌流程只写一遍。
    /// </summary>
    public sealed class 手牌 : 卡牌区
    {
        public const int 上限 = 10;

        private readonly List<卡牌实例> 牌 = new List<卡牌实例>();

        public int 数量 => 牌.Count;

        public bool 已满 => 牌.Count >= 上限;

        public IReadOnlyList<卡牌实例> 全部 => 牌.AsReadOnly();

        public 卡牌实例 取(int 下标) => 下标 >= 0 && 下标 < 牌.Count ? 牌[下标] : default;

        /// <summary>加入手牌。满了返回 false，且**不消耗**这张牌——调用方要把它退回去。</summary>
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

        public void 清空() => 牌.Clear();
    }
}
