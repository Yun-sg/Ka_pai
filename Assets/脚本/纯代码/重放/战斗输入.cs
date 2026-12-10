using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 一场战斗的完整输入：随机种子 + 指令序列。
    /// 就这两样，别的什么都不存。这是第 4 周最重要的一条纪律——
    /// 一旦开始往日志里塞"抽到了什么牌""血量剩多少"，日志就从输入退化成了输出，
    /// 重放会永远"成功"，哪怕规则已经改坏了。
    /// </summary>
    public sealed class 战斗输入
    {
        public ulong 种子 { get; }

        /// <summary>指令按发生顺序排列。顺序本身是输入的一部分。</summary>
        public IReadOnlyList<战斗命令> 命令 { get; }

        public 战斗输入(ulong 种子, IEnumerable<战斗命令> 命令)
        {
            this.种子 = 种子;
            // 拷一份再只读暴露：调用方事后改自己的列表，不该影响已经封存的这场输入
            this.命令 = new List<战斗命令>(命令).AsReadOnly();
        }

        /// <summary>换一个种子，指令原封不动。G1 的第二条判据靠这个方法。</summary>
        public 战斗输入 换种子(ulong 新种子) => new 战斗输入(新种子, 命令);

        /// <summary>去掉最后 N 条指令，用来验证"少一条输入，结果必须跟着变"。</summary>
        public 战斗输入 去掉末尾(int 条数)
        {
            int 保留 = 命令.Count - 条数;
            if (保留 < 0) 保留 = 0;

            var 副本 = new List<战斗命令>(保留);
            for (int i = 0; i < 保留; i++) 副本.Add(命令[i]);
            return new 战斗输入(种子, 副本);
        }
    }
}
