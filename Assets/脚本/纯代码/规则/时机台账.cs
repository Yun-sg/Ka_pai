using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 记录"这一场战斗里，哪些效果已经执行过"。
    /// 对外只有一个问题：这个键是不是第一次出现。是 → 该执行；不是 → 跳过。
    ///
    /// 每场战斗一个实例，禁止 static、禁止单例：
    /// 一旦共享，第二场战斗会继承第一场的全部记录，所有轮初效果都会被判成"已执行"，直接静默失效。
    /// </summary>
    public sealed class 时机台账
    {
        private readonly HashSet<幂等键> 已执行 = new HashSet<幂等键>();

        /// <summary>已登记的键数量。用来断言"重复触发不新增键"。</summary>
        public int 已记录条数 => 已执行.Count;

        public bool 是否已执行(幂等键 键) => 已执行.Contains(键);

        /// <summary>
        /// 登记一次执行。第一次见到这个键返回 true（调用方该执行），重复返回 false（调用方该跳过）。
        /// 判断和登记是同一步，中间没有可插入的窗口——分成"先问后写"两步，并发或重入时会双执行。
        /// </summary>
        public bool 首次执行(幂等键 键) => 已执行.Add(键);

        /// <summary>新的一场战斗开始时清空。重放时必须从空的台账起跑，否则结果取决于上一场跑过什么。</summary>
        public void 清空() => 已执行.Clear();
    }
}
