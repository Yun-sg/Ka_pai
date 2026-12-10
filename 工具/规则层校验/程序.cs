using System;
using System.Collections.Generic;
using 海市.核心;

namespace 规则层校验
{
    /// <summary>
    /// 把规则层两套自测的结果打到控制台，并作为进程退出码返回。
    /// 红字只留给失败：通过的条目不制造噪音，失败才让人一眼看见。
    /// </summary>
    internal static class 程序
    {
        private static int Main()
        {
            int 失败数 = 0;
            int 总数 = 0;

            汇总(自测回合状态机.运行(), ref 总数, ref 失败数);
            汇总(自测编译.运行(), ref 总数, ref 失败数);

            Console.WriteLine();
            Console.WriteLine($"共 {总数} 条断言，失败 {失败数} 条。");

            // 样例战斗的指纹。它不是断言，是给跨进程比对用的：
            // 分两次运行本程序，这两行必须一模一样。对不上就说明有东西没锁住——
            // 比如遍历了 HashSet/Dictionary、用了 DateTime、或者引入了浮点累加。
            var 录制 = new 战斗录制(20261210UL);
            录制.开局();
            for (int 轮 = 1; 轮 <= 10; 轮++)
            {
                录制.提交确认(玩家位.甲);
                录制.提交确认(玩家位.甲);
                录制.提交确认(玩家位.乙);
            }
            var 样例 = 战斗回放.跑一遍(录制.取输入());
            Console.WriteLine($"样例战斗指纹 {样例.指纹:X16}　事件 {样例.事件.Count} 条　终局轮次 {样例.轮次}");

            return 失败数 == 0 ? 0 : 1;
        }

        private static void 汇总(IReadOnlyList<string> 行集, ref int 总数, ref int 失败数)
        {
            foreach (var 一行 in 行集)
            {
                if (一行.StartsWith("失败")) 失败数++;
                else if (一行.StartsWith("通过")) 总数++;

                Console.WriteLine(一行);
            }
        }
    }
}
