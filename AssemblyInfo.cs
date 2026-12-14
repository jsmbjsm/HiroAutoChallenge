using CesiumLoader.SDK.Manifests;

// 程序集级元数据，供加载器与 apcsm 读取（权威位置，不触发类型加载）
[assembly: ModManifest("希罗自动应战", "1.0.1", "jsmbjsm",
    "二阶堂希罗被「不正确」标记的怪物挡住时自动应战，仅 PVE 合作挑战生效。",
    Permissions = ModPermission.ReadGameState | ModPermission.GameActions,
    SdkVersion = "4.2.4",
    Platforms = ModPlatform.Windows)]
