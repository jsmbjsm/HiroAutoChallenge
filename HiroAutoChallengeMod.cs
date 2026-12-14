using CesiumLoader.SDK.Mods;

namespace HiroAutoChallenge {
    /// <summary>二阶堂希罗自动应战模组：被动「正义的执行者」让「放过」不可用时，自动替你确认挑战。</summary>
    public sealed class HiroAutoChallengeMod : ModBase {
        private Features.ChallengeService? _service;

        public override string Name => "HiroAutoChallenge";
        public override string Version => "1.0.1";
        public override string Author => "jsmbjsm";
        public override string Description => "希罗被「不正确」标记的怪物挡住时自动应战，仅 PVE 合作挑战生效。";

        public override void OnInitialize() {
            _service = new Features.ChallengeService(this);
            _service.Initialize();
        }

        // 配置热重载后由 SDK 主线程回调，替代每帧轮询
        public override void OnConfigChanged() => _service?.Reload();

        public override void OnUnload() {
            _service?.Clear();
            _service = null;
        }
    }
}
