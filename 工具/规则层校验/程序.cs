using System;
using 海市.核心;

namespace 规则层校验
{
    /// <summary>
    /// 把 自测回合状态机 的结果打到控制台，并作为进程退出码返回。
    /// 红字只留给失败：通过的条目不制造噪音，失败才让人一眼看见。
    /// </summary>
    internal static class 程序
    {
        private static int Main()
        {
            int 失败数 = 0;
            int 总数 = 0;

            foreach (var 一行 in 自测回合状态机.运行())
            {
                if (一行.StartsWith("失败")) 失败数++;
                else if (一行.StartsWith("通过")) 总数++;

                Console.WriteLine(一行);
            }

            Console.WriteLine();
            Console.WriteLine($"共 {总数} 条断言，失败 {失败数} 条。");

            return 失败数 == 0 ? 0 : 1;
        }
    }
}
