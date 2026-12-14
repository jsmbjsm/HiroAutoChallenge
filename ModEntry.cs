using CesiumLoader.SDK.Configuration;
using CesiumLoader.SDK.Manifests;
using CesiumLoader.SDK.Mods;

namespace HiroAutoChallenge {
    public static class ModEntry {
        public static void Main() {
            SdkManifest.ExportSidecar();
            ModBase.Run(new HiroAutoChallengeMod(), tag: "HiroAutoChallenge");
        }

        /// <summary>
        /// 配置默认值与说明的唯一真源：运行时初始化调用，apcsm sync 构建期离线导出到 config.json。
        /// </summary>
        [ModConfigDefaults]
        public static void PopulateDefaults(ModConfig cfg) {
            if (cfg == null) return;
            cfg.SetDefault("auto.enabled", true, ConfigDoc.All("总开关：希罗被【不正确】标记的怪物挡住时自动应战"));
            cfg.SetDefault("auto.requireHiro", true, ConfigDoc.All("仅当自己使用二阶堂希罗（307）时生效"));
            cfg.SetDefault("auto.skipEncounterWindow", true, ConfigDoc.All("在遭遇窗口出现前直接确认挑战；关闭后改由原版窗口手动点击"));
            cfg.SetDefault("auto.logActions", true, ConfigDoc.All("记录每次自动应战的目标与依据"));
            cfg.SetDefault("auto.debug", false, ConfigDoc.All("排查用：输出被忽略的挑战请求原因"));
        }
    }
}
