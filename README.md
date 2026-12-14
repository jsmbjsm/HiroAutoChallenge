# 希罗自动应战（HiroAutoChallenge）

CesiumLoader 模组：使用**二阶堂希罗（HeroId 307）**时，被【不正确】标记的怪物挡住、游戏只允许挑战时，自动替你应答「挑战」。

## 原理

- 通过 `PredictActionPreDispatch.BeforeDispatch` 在服务器「要不要打这一场」预测动作（5047）到达本机前介入；
- 只判断目标怪物身上的 Buff 是否含 PVE 版【不正确】（真实 ID `3071402`），不修改骰点、Buff 或属性；
- 条件满足时调用原版 `FightLogic.RequestAskBattleC2S(sn, true)` 抢先应答，返回 `true` 吃掉原版弹窗；
- 任何一步不成立都返回 `false`，回退到原版手动选择；
- 按 `sn` 去重，换局 / 离开房间时清空缓存；
- 配置通过 `OnConfigChanged` 热重载，无每帧轮询。

## 限制

- 仅 PVE 合作挑战（`room.IsPVE()`，排除 MapType 2 / 10）；
- 不处理 PVP、观战、回放与未知地图；
- 默认仅希罗生效（`auto.requireHiro`）。

## 配置

`AstralParty_ModLoader/mods/HiroAutoChallenge/config.json`

| 键 | 默认 | 说明 |
|---|---|---|
| `auto.enabled` | true | 总开关 |
| `auto.requireHiro` | true | 仅希罗（307）时生效 |
| `auto.skipEncounterWindow` | true | 在遭遇窗口出现前直接确认挑战 |
| `auto.logActions` | true | 记录自动应战日志 |
| `auto.debug` | false | 排查用：输出被忽略的挑战请求原因 |

## 编译与发布

使用 apcsm（`dotnet tool install -g apcsm`）：

```bash
apcsm refs .      # 准备 SDK / 分析器 / 游戏引用
apcsm check .     # 静态预检
apcsm build .     # 构建并同步 sidecar 与 config.json
apcsm package .   # 生成分发 zip
apcsm deploy .    # 部署到本机游戏 mods 目录
```

也可以直接 `dotnet build -c Release`（需 `refs/` 下放好 SDK 与 `refs/game/` 游戏程序集）。

## 安装

把 `HiroAutoChallenge-*.zip` 解压到 `游戏目录/AstralParty_ModLoader/mods/`，或通过 AstralParty.Toys 导入。

重启游戏生效。
