using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 一键生成第 3 周的灰盒验收场景。
///
/// 为什么用菜单生成而不是手摆：相机、脚本挂载、保存路径全由代码固定，
/// 不会出现"手摆完了忘记提交 .meta"或"场景里挂错组件"这类无意义的排查。
/// 以后要新建别的测试场景，照抄这个文件改中间那段就行。
///
/// 用法：菜单栏「海市 / 生成灰盒场景（第3周）」，生成后自动打开，直接 Play。
/// </summary>
public static class 灰盒场景生成器
{
    private const string 场景目录 = "Assets/场景";
    private const string 场景路径 = 场景目录 + "/灰盒.unity";

    [MenuItem("海市/生成灰盒场景（第3周）")]
    public static void 生成()
    {
        // Unity 不允许在运行时切场景：NewScene / SaveCurrentModifiedScenesIfUserWantsTo
        // 在 Play 模式下一律抛 InvalidOperationException。先拦下来，给一句人话，
        // 而不是让人对着堆栈猜。
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("正在 Play 模式，无法生成场景：先按编辑器顶部的 Stop 退出运行，再点本菜单。");
            return;
        }

        // 当前场景可能有未保存改动，先问一句再走，别把人正在调的东西冲掉
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!AssetDatabase.IsValidFolder(场景目录))
            AssetDatabase.CreateFolder("Assets", "场景");

        var 场景 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 相机：灰盒是 IMGUI，没相机也能画，但背后会一直挂着"无相机渲染"的提示，很吵
        var 相机物体 = new GameObject("主相机");
        相机物体.tag = "MainCamera";
        相机物体.transform.position = new Vector3(0f, 0f, -10f);
        var 相机 = 相机物体.AddComponent<Camera>();
        相机.clearFlags = CameraClearFlags.SolidColor;
        相机.backgroundColor = new Color(0.10f, 0.10f, 0.12f);

        // 两个脚本都住在 Assembly-CSharp（表现层没有 asmdef），
        // 而本文件在编辑器程序集里，编译期看不见它们，只能按类型名取。
        var 灰盒 = new GameObject("灰盒");
        if (!挂载(灰盒, "灰盒面板") || !挂载(灰盒, "测试入口"))
        {
            Debug.LogError("灰盒场景未生成：先解决 Console 里的编译错误，再重跑菜单「海市/生成灰盒场景（第3周）」。");
            return;
        }

        EditorSceneManager.SaveScene(场景, 场景路径);
        AssetDatabase.Refresh();

        Debug.Log($"灰盒场景已生成并打开：{场景路径}　直接按 Play，Console 应先刷出 26 条自测通过。");
    }

    private static bool 挂载(GameObject 目标, string 类型名)
    {
        Type 类型 = Type.GetType(类型名 + ", Assembly-CSharp");
        if (类型 == null)
        {
            Debug.LogError($"找不到类型「{类型名}」，Assets/脚本/表现 可能还没编译成功。");
            return false;
        }

        目标.AddComponent(类型);
        return true;
    }
}
