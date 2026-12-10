# Ka_pai

《海市：牌灵纪元》的 Unity 工程。第三人称现代都市 MMO，卡牌规则由玩家自建。

- 引擎：**Unity 2022.3.62f3c1**（本机 E 盘安装版本，新建工程与后续打开都用它）
- 策划案：https://my.feishu.cn/docx/RqgPdygxyojTrUxFgPUcf83yn5d
- 学习计划：https://my.feishu.cn/docx/EXlKdAJPyoPLSqx16IYcYSpcneh

## 目录约定

```
Assets/
  Scripts/
    Core/        纯 C# 结算逻辑，禁止引用 UnityEngine
    Runtime/     场景、相机、输入、表现
    Editor/      编辑器工具（节点图、配置导出）
  Scenes/
  Art/
  Config/        ScriptableObject 源数据
Tests/           单元测试
```

`Assets/Scripts/Core` 是整个项目的核心约束：**它不引用 UnityEngine**，因此能在跑批测试里被单独调用。这条边界一旦破了，重放和服务器复用都会失效。

## 每天两个动作

```
git add .
git commit -m "做了什么"
git push
```

提交粒度按“一件能说清的事”切，不要攒到周末。灰盒阶段也应该每天提交。

## 阶段门禁

- G1：同一场战斗重放 1000 次，事件顺序与数值完全一致
- G2：策划案全部构点与资源算例复算通过，超支与互斥能被拒绝
- G3：五人灰盒里走位与出牌都能独立改变结果

## 注意

仓库目前是 Public。代码和工程配置任何人可见，如需保密在 GitHub 设置里改为 Private。

## 本机 Git 说明

这台机器用 schannel 做 TLS 会卡在证书吊销检查上，已在全局配置里改用 OpenSSL 后端，并指向导出的 Windows 根证书包。换电脑或重装系统后需要重新配置，否则 `push` 会报 `CRYPT_E_NO_REVOCATION_CHECK`。