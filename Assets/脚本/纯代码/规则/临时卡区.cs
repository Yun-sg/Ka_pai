using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 临时卡区。5.1：临时卡**不占手牌上限**，并且"轮末消失"（9.5 第 4 条最后一步）。
    ///
    /// 为什么不直接塞进手牌：手牌上限 10 是"防止无限囤积"的护栏，
    /// 临时卡一旦进去就能靠反复生成把 10 格填满——一条卡把对面的手牌上限打通了。
    /// 单独一个区，上限才管得住；所以这里的张数不设上限，
    /// 一手牌 10 张 + 场上 N 张临时卡，是玩家这一轮真正能动用的全部。
    ///
    /// 不设上限也不会失控：一张卡能生成几张，在编译期就被 64 子事件与环检测钉死了。
    /// </summary>
    public sealed class 临时卡区 : 卡牌区
    {
        private readonly List<卡牌实例> 牌 = new List<卡牌实例>();

        public int 数量 => 牌.Count;

        public IReadOnlyList<卡牌实例> 全部 => 牌.AsReadOnly();

        public 卡牌实例 取(int 下标) => 下标 >= 0 && 下标 < 牌.Count ? 牌[下标] : default;

        public void 加入(卡牌实例 卡) => 牌.Add(卡);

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
