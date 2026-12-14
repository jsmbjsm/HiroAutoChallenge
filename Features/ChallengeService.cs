using System;
using System.Collections.Generic;
using CesiumLoader.SDK.Configuration;
using CesiumLoader.SDK.Gameplay;
using CesiumLoader.SDK.Logging;
using CesiumLoader.SDK.Mods;
using Core.Net;
using GameLogic;
using party.model;
using party.protocol;

namespace HiroAutoChallenge.Features {
    /// <summary>
    /// 在服务器的「要不要打这一场」预测动作（5047）到达本机前抢先应答。
    /// 只判断目标怪物是否带有希罗的【不正确】，不修改骰点、Buff 或属性。
    /// </summary>
    internal sealed class ChallengeService {
        // 二阶堂希罗的角色 ID
        private const int HiroHeroId = 307;
        // PVE 版【不正确】：希罗无法放过本单位，攻击本单位时攻击力 +2
        // 注意：30714021 是本地化字符串 key，3071402 才是真实 Buff ID
        private const int IncorrectBuffPve = 3071402;
        // 服务器动作 5047 = FightLogic.AskFight
        private const int ChallengeActionId = 5047;

        private readonly ModBase _owner;
        private readonly HashSet<long> _attempted = new HashSet<long>();
        private bool _configured;
        private bool _subscribed;
        private bool _enabled = true;
        private long _roomId;
        private long _roomCreatedAt;

        internal ChallengeService(ModBase owner) => _owner = owner;

        /// <summary>生命周期开始时调用一次：读取配置并安装监听。</summary>
        internal void Initialize() => Reload();

        /// <summary>配置热重载后调用：重新同步开关与订阅状态。</summary>
        internal void Reload() {
            try {
                InitConfig();
                _enabled = Enabled("auto.enabled");
                if (_enabled && Enabled("auto.skipEncounterWindow")) Subscribe();
                else Unsubscribe();
            } catch (Exception ex) {
                _enabled = false;
                Unsubscribe();
                SdkLog.Warn("HiroAutoChallenge", "配置应用失败，保留手动挑战：" + ex.Message);
            }
        }

        /// <summary>模组卸载时调用：取消订阅并清空缓存。</summary>
        internal void Clear() {
            Unsubscribe();
            ResetRoom();
        }

        private bool Enabled(string key, bool fallback = true) => _owner.Config?.GetBool(key, fallback) ?? fallback;

        private void InitConfig() {
            if (_configured || _owner.Config == null) return;
            ModEntry.PopulateDefaults(_owner.Config);
            _owner.Config.SaveIfDirty();
            _configured = true;
        }

        private void Subscribe() {
            if (_subscribed) return;
            PredictActionPreDispatch.BeforeDispatch += OnBeforeDispatch;
            _subscribed = true;
            GameEvents.StartAutoHook();
        }

        private void Unsubscribe() {
            if (!_subscribed) return;
            PredictActionPreDispatch.BeforeDispatch -= OnBeforeDispatch;
            _subscribed = false;
        }

        private bool OnBeforeDispatch(PredictActionRequest request) {
            try {
                if (request == null || request.ActionId != ChallengeActionId || request.Sn <= 0) return false;
                if (!Enabled("auto.enabled")) return false;
                Debug($"收到挑战请求：sn={request.Sn}，player={request.PlayerId}");
                if (!TryGetContext(out var logic, out var room, out var self)) {
                    Debug("上下文不满足（非 PVE / 非希罗 / 数据未就绪）");
                    return false;
                }
                if (request.PlayerId != self.player.Id) return false;
                if (room._finishSn.Contains(request.Sn) || _attempted.Contains(request.Sn)) return false;

                var data = request.Data;
                if (data == null || data.Length == 0) return false;
                var c2s = ByteBuf.ReadObject<AskBattleC2S>(data);
                // FightBack 表示反击，客户端本来就会自动应答，不能再抢
                if (c2s == null || c2s.FightBack) return false;

                var target = logic.battle.GetPlayerDataById(c2s.AskPlayerId);
                if (target?.player == null || target.player.Id != c2s.AskPlayerId) return false;
                if (target.characterType != CharacterType.Monster) return false;
                if (!HasIncorrect(target)) {
                    Debug($"挑战目标没有【不正确】：目标 PlayerId={target?.player?.Id}");
                    return false;
                }

                _attempted.Add(request.Sn);
                var result = logic.fight.RequestAskBattleC2S(request.Sn, true);
                if (result == null) {
                    _attempted.Remove(request.Sn);
                    SdkLog.Warn("HiroAutoChallenge", $"原版挑战请求未返回结果，保留手动操作；sn={request.Sn}");
                    return false;
                }
                if (Enabled("auto.logActions")) {
                    SdkLog.Info("HiroAutoChallenge",
                        $"自动应战：玩家 {self.player.Id} 挑战目标 {target.player.Id}；sn={request.Sn}");
                }
                return true;
            } catch (Exception ex) {
                Debug("抢先应答失败，保留原版流程：" + ex.GetType().Name + ": " + ex.Message);
                return false;
            }
        }

        private bool TryGetContext(out GameLogicManager logic, out RoomInfo room, out BattlePlayerData self) {
            logic = null!;
            room = null!;
            self = null!;
            if (!GameLogicManager.hasInstance || !Core.Scene.SceneManager.hasInstance) {
                ResetRoom();
                return false;
            }

            logic = GameLogicManager.inst;
            var roomLogic = logic.room;
            room = roomLogic?.curRoomInfo!;
            if (room == null || roomLogic == null || !roomLogic.IsInRoom) {
                ResetRoom();
                return false;
            }

            // 换局或重开时清空去重缓存，避免新一局的 Sn 与上一局重合被误跳过
            if (_roomId != room.Id || _roomCreatedAt != room.CreateTime) {
                _roomId = room.Id;
                _roomCreatedAt = room.CreateTime;
                _attempted.Clear();
            }

            // 只处理 PVE 合作挑战
            if (!room.IsPVE() || room.MapType == 2 || room.MapType == 10) return false;

            long selfId = logic.account.GetPlayerID();
            if (selfId <= 0) return false;
            self = logic.battle.GetPlayerDataById(selfId)!;
            if (self?.player?.Hero == null) return false;
            if (self.characterType != CharacterType.Hero || self.Property == null || self.Property.HP.Value <= 0) return false;
            if (Enabled("auto.requireHiro") && self.player.Hero.HeroId != HiroHeroId) return false;
            return true;
        }

        private void ResetRoom() {
            _roomId = 0;
            _roomCreatedAt = 0;
            _attempted.Clear();
        }

        private static bool HasIncorrect(BattlePlayerData target) {
            var buffs = target.buffContainer;
            return buffs != null && buffs.Contain(IncorrectBuffPve);
        }

        private void Debug(string message) {
            // 默认关闭，与 InitConfig 中的默认值保持一致
            if (Enabled("auto.debug", false)) SdkLog.Info("HiroAutoChallenge", "[DEBUG] " + message);
        }
    }
}
