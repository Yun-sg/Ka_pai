using System.Globalization;
using System.Text;

namespace 海市.核心
{
    /// <summary>
    /// 规则指纹：由规则图本身算出来的身份，忽略名称、图标与作者（7.5）。
    /// 改名不会复制另一个词条的逻辑——名字变了指纹不变，改了参数指纹就变。
    ///
    /// 参与指纹的：稀有度、耗能、负荷、资源消耗与资源类型、每个效果节点（含临时卡递归）、
    /// 每个词条的模板标识与参数、每个字段标识。
    /// 不参与的：卡名、词条的自定义名字、图标、作者。
    ///
    /// 注意：字段参与指纹是刻意的——它是这张卡的构筑身份。但字段**不参与构点成本**，
    /// 所以"增删字段成本不变、指纹变"正是 8.2 与 G3 判据要的形状。
    /// </summary>
    public static class 规则指纹
    {
        public static ulong 算(卡牌蓝本 卡)
        {
            var 文本 = new StringBuilder();
            追加(文本, 卡);
            return 哈希.Fnv1a64(Encoding.UTF8.GetBytes(文本.ToString()));
        }

        private static void 追加(StringBuilder 文本, 卡牌蓝本 卡)
        {
            文本.Append(卡.稀有度).Append('|')
                .Append(数(卡.耗能)).Append('|')
                .Append(数(卡.负荷点数)).Append('|')
                .Append(数(卡.资源消耗点数)).Append('|')
                .Append(卡.资源).Append('|');

            for (int i = 0; i < 卡.效果.Count; i++)
            {
                效果节点 节点 = 卡.效果[i];
                文本.Append(节点.类型).Append(':').Append(数(节点.点数));

                if (节点.临时卡 != null)
                {
                    文本.Append('{');
                    追加(文本, 节点.临时卡); // 临时卡自己也是一张卡，规则身份同样要算进去
                    文本.Append('}');
                }

                文本.Append(';');
            }

            文本.Append('|');
            for (int i = 0; i < 卡.词条.Count; i++)
            {
                // 只取模板与参数，玩家起的名字不进指纹
                文本.Append(卡.词条[i].模板标识).Append(':').Append(数(卡.词条[i].参数)).Append(';');
            }

            文本.Append('|');
            for (int i = 0; i < 卡.字段.Count; i++)
                文本.Append(卡.字段[i].标识).Append(';');
        }

        /// <summary>整数一律按不变文化写，避免不同区域设置产出不同字符串。</summary>
        private static string 数(int 值) => 值.ToString(CultureInfo.InvariantCulture);
    }
}
