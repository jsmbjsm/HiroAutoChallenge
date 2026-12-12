# 希罗自动应战（HiroAutoChallenge）

CesiumLoader 模组：使用**二阶堂希罗（HeroId 307）**时，被【不正确】标记的怪物挡住、游戏只允许挑战时，自动替你应答「挑战」。

## 原理

- 被动「正义的执行者」会让服务器在 `party.model.BattleRole` 上把 `CanNotFightBack` 置为 true；
- 模组只读该字段，不修改骰点 / Buff / 属性；
- 判定稳定 150ms 后，调用 `GameActions.AskBattle(true, sn)`，与玩家点「挑战」走同一条上行链路；
- 同一场战斗（`battleId`）只应答一次。

## 限制

- 仅 PVE 合作挑战（`room.IsPVE()` 且 `MapModeGroup == 1`）；
- 不处理 PVP、观战、回放、强制教学与未知地图；
- 默认仅希罗生效（`auto.requireHiro`）。

## 配置

`AstralParty_ModLoader/mods/HiroAutoChallenge/config.json`

| 键 | 默认 | 说明 |
|---|---|---|
| `auto.enabled` | true | 总开关 |
| `auto.requireHiro` | true | 仅希罗（307）时生效 |
| `auto.logActions` | true | 记录自动应战日志 |

## 编译

需要 .NET SDK，`refs/` 下放置：

- `CesiumLoader.SDK.dll`（加载器 SDK）
- `AstralParty.Runtime.dll`、`UnityEngine.CoreModule.dll`、`UniTask.dll`、`Google.Protobuf.Runtime.dll`（从游戏热更资源提取）

```bash
dotnet build -c Release
```

## 安装

把 `bin/Release/netstandard2.0/` 下的 `HiroAutoChallenge.dll` 与 `HiroAutoChallenge.json` 复制到：

```
游戏目录/AstralParty_ModLoader/mods/HiroAutoChallenge/
```

重启游戏生效。
