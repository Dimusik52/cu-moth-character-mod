using CUCoreLib.Networking;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod.Patches
{
    internal static class TogetherCharacterPatch
    {
        private static readonly Dictionary<ushort, Body> BodiesByPlayerId = new();
        private static readonly Dictionary<ushort, string> CharactersByPlayerId = new();

        private static readonly HashSet<Body> PendingRestoredBodies = new();

        private const string CharacterChannel = "cu.mothcharactermod.character";
        private static bool _hostSelectionSent;

        private const string SelectionChannel = "cu.mothcharactermod.selection";

        private const string GlideChannel = "cu.mothcharactermod.glide";
        private const string AirJumpChannel = "cu.mothcharactermod.airjump";
        private const string BiteChannel = "cu.mothcharactermod.bite";

        private static MethodInfo _getSyncInfoByItem;
        private static MethodInfo _getSyncInfoById;
        private static MethodInfo _checkItemReach;
        private static ConstructorInfo _networkIdConstructor;
        private static PropertyInfo _syncInfoNetworkId;
        private static PropertyInfo _syncInfoItem;
        private static FieldInfo _networkIdValue;

        private static Type _netBodyType;
        private static MethodInfo _forceCharacterHealth;
        internal static void Register(Harmony harmony) 
        {
            RegisterBodyLogging(harmony);
            MultiplayerApi.RegisterClientHandler(CharacterChannel, ReceiveCharacter);
            MultiplayerApi.RegisterSyncModule("cu.mothcharactermod.characters", 
                CaptureCharacterSnapshot, ApplyCharacterSnapshot);

            var type = AccessTools.TypeByName("Together.CharacterSelectWait");
            if (type == null) return;
            
            RegisterLocalReadiness(harmony);
            RegisterStaminaSyncLogging(harmony);
            RegisterServerHandlers();

            var target = AccessTools.Method(type, "Server_SetReady");
            if (target == null)
            {
                Plugin.Logger.LogWarning("[Together] Server_SetReady was not found");
                return;
            }

            var prefix = AccessTools.Method(
                typeof(TogetherCharacterPatch), nameof(LogServerReady));
            harmony.Patch(target, prefix: new HarmonyMethod(prefix));
            Plugin.Logger.LogInfo("[Together] Ready logging enabled");
        }

        private static void LogServerReady(object[] __args)
        {
            Plugin.Logger.LogInfo($"[Together] player={__args[0]} ready={__args[1]} character={__args[2]}");
        }

        private static void RegisterBodyLogging(Harmony harmony)
        {
            var syncBodyType = AccessTools.TypeByName("Together.SyncBody");
            if (syncBodyType == null) return;

            var target = AccessTools.Method(syncBodyType, "CreateCharacter");
            if (target == null)
            {
                Plugin.Logger.LogWarning("[Together] SyncBody.CreateCharacter was not found");
                return;
            }

            var postfix = AccessTools.Method(typeof(TogetherCharacterPatch), nameof(LogCreatedBody));

            harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            Plugin.Logger.LogInfo("[Together] Body logging enabled");
        }

        private static void LogCreatedBody(object __instance, bool __result)
        {
            if (!__result) return;

            var netBody = AccessTools.Field(__instance.GetType(), "nb")?.GetValue(__instance);
            if (netBody == null) return;

            var netBodyType = netBody.GetType();
            var player = AccessTools.Property(netBodyType, "plr")?.GetValue(netBody);
            var body = AccessTools.Property(netBodyType, "body")?.GetValue(netBody) as Body;

            if (player == null || body == null)
            {
                return;
            }

            var playerType = player.GetType();
            var playerId = AccessTools.Property(playerType, "playerId")?.GetValue(player);
            var isLocal = AccessTools.Property(playerType, "IsLocal")?.GetValue(player);

            if (playerId == null || AccessTools.Field(playerId.GetType(), "id")?.GetValue(playerId) is not ushort id)
                return;

            BodiesByPlayerId[id] = body;

            if (PendingRestoredBodies.Remove(body))
                PublishRestoredMoth(id);

            if (MultiplayerApi.IsHost && isLocal is true && PreRunScriptPatch.PreRunPatch.MothSelectedInTogether)
            {
                CharactersByPlayerId[id] = MothCharacter.CharacterId;
                if (!_hostSelectionSent)
                {
                    _hostSelectionSent = true;
                    var sent = MultiplayerApi.Broadcast(CharacterChannel, new JObject
                    {
                        ["playerId"] = id,
                        ["characterId"] = MothCharacter.CharacterId
                    });

                    Plugin.Logger.LogInfo($"[Together] Moth broadcast: player={id}, sent={sent}");
                }
            }
            TryApplyCharacter(id);
        }

        private static void TryApplyCharacter(ushort id)
        {
            if (!CharactersByPlayerId.TryGetValue(id, out var characterId) ||
                characterId != MothCharacter.CharacterId ||
                !BodiesByPlayerId.TryGetValue(id, out var body) ||
                body == null ||
                body.charType != 0 ||
                body.GetComponent<MothCharacter>() != null)
            { 
                return; 
            }

            body.gameObject.AddComponent<MothCharacter>();
            MothCharacter.ApplyStartingSkills(body);
            Plugin.Logger.LogInfo($"[Together] Assigned characterId={characterId} player={id}");
        }

        private static void ReceiveCharacter(JToken payload)
        {
            if (payload is not JObject data ||
                !ushort.TryParse(data["playerId"]?.ToString(), out var id) ||
                !TryReadCharacterId(data, out var characterId))
            {
                return;
            }

            ApplySelection(id, characterId);
        }

        private static void RegisterLocalReadiness(Harmony harmony)
        {
            var characterSelectWaitType = AccessTools.TypeByName("Together.CharacterSelectWait");
            if (characterSelectWaitType == null) return;

            var target = AccessTools.Method(characterSelectWaitType, "SetLocalReady");
            if (target == null)
            {
                Plugin.Logger.LogWarning("[Together] CharacterSelectWait.SetLocalReady was not found");
                return;
            }

            var postfix = AccessTools.Method(typeof(TogetherCharacterPatch), nameof(SendClientSelection));

            harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            Plugin.Logger.LogInfo("[Together] Local readiness enabled");
        }

        private static void SendClientSelection(bool ready)
        {
            if (!ready ||
                !MultiplayerApi.IsRunning ||
                MultiplayerApi.IsHost)
            {
                return;
            }

            var characterId = PreRunScriptPatch.PreRunPatch.MothSelectedInTogether ? MothCharacter.CharacterId : null;

            var sent = MultiplayerApi.SendToServer(SelectionChannel, new JObject
            {
                ["characterId"] = new JValue(characterId)
            });

            Plugin.Logger.LogInfo($"[Together] Client selection sent={sent}");
        }

        private static void RegisterServerHandlers()
        {
            var bridge = AccessTools.TypeByName("CUCoreLib.Networking.MultiplayerBridge");
            var register = bridge == null ? null : AccessTools.Method(
                bridge,
                "RegisterServerHandler",
                new[] { typeof(string), typeof(Func<uint, JToken, JToken>) });

            if (register == null)
            {
                Plugin.Logger.LogWarning("[Together] Moth server handlers are unavailable");
                return;
            }

            Func<uint, JToken, JToken> handler = LogClientSelection;
            register.Invoke(null, new object[] { SelectionChannel, handler });

            Func<uint, JToken, JToken> glideHandler = ReceiveGlideInput;
            register.Invoke(null, new object[] { GlideChannel, glideHandler });

            Func<uint, JToken, JToken> airJumpHandler = ReceiveAirJumpRequest;
            register.Invoke(null, new object[] { AirJumpChannel, airJumpHandler });

            if (ResolveBiteItemSync())
            {
                Func<uint, JToken, JToken> biteHandler = ReceiveBiteRequest;
                register.Invoke(null, new object[] { BiteChannel, biteHandler });
            }
            else
            {
                Plugin.Logger.LogWarning("[Together] Could not resolve item synchronization for Moth bites");
            }
        }

        private static bool ResolveBiteItemSync()
        {
            _netBodyType = AccessTools.TypeByName("Together.NetBody");
            var medicalSyncType = AccessTools.TypeByName("Together.MedicalSync");

            _forceCharacterHealth = medicalSyncType != null && _netBodyType != null
                ? AccessTools.Method(medicalSyncType, "ForceHealth", new[] { _netBodyType })
                : null;

            var itemSync = AccessTools.TypeByName("Together.ItemSync");
            var syncInfo = AccessTools.TypeByName("Together.SyncInfo");
            var networkId = AccessTools.TypeByName("Together.knetid");
            if (itemSync == null || syncInfo == null || networkId == null)
                return false;

            var outSyncInfo = syncInfo.MakeByRefType();
            _getSyncInfoByItem = AccessTools.Method(
                itemSync, "TryGetItemSyncInfo", new[] { typeof(Item), outSyncInfo });
            _getSyncInfoById = AccessTools.Method(
                itemSync, "TryGetItemSyncInfo", new[] { networkId, outSyncInfo });
            _checkItemReach = AccessTools.Method(
                itemSync, "CheckIfBodyReachThisItem",
                new[] { typeof(Item), typeof(Body), typeof(float), typeof(bool) });
            _networkIdConstructor = AccessTools.Constructor(networkId, new[] { typeof(ushort) });
            _syncInfoNetworkId = AccessTools.Property(syncInfo, "syncId");
            _syncInfoItem = AccessTools.Property(syncInfo, "item");
            _networkIdValue = AccessTools.Field(networkId, "id");

            return _getSyncInfoByItem != null && _getSyncInfoById != null &&
                _networkIdConstructor != null && _syncInfoNetworkId != null &&
                _syncInfoItem != null && _networkIdValue != null;
        }

        private static JToken LogClientSelection(uint senderId, JToken payload)
        {
            if (senderId > ushort.MaxValue ||
                payload is not JObject data ||
                !TryReadCharacterId(data, out var characterId))
            {
                return null;
            }

            var id = (ushort)senderId;
            ApplySelection(id, characterId);

            var sent = MultiplayerApi.Broadcast(CharacterChannel, new JObject
            {
                ["playerId"] = id,
                ["characterId"] = new JValue(characterId)
            });

            Plugin.Logger.LogInfo($"[Together] Selection broadcast: player={id} characterId={characterId ?? "null"} sent={sent}");

            return null;
        }

        private static JToken ReceiveGlideInput(uint senderId, JToken payload)
        {
            if (senderId > ushort.MaxValue ||
                payload is not JObject data ||
                data["held"] is not JValue held ||
                held.Type != JTokenType.Boolean ||
                !BodiesByPlayerId.TryGetValue((ushort)senderId, out var body) ||
                body == null)
                return null;

            var moth = body.GetComponent<MothCharacter>();
            if (moth == null)
                return null;

            moth.WantsToGlide = (bool)held;
            Plugin.Logger.LogInfo($"[GlideInput] player={senderId} held={moth.WantsToGlide}");
            return null;
        }

        internal static void SendGlideInput(MothCharacter moth, bool held)
        {
            if (!MultiplayerApi.IsRunning || MultiplayerApi.IsServer ||
                moth.LastSentGlideHeld == held)
                return;

            if (MultiplayerApi.SendToServer(
                GlideChannel, new JObject { ["held"] = held }, true))
            {
                moth.LastSentGlideHeld = held;
            }
        }

        internal static bool SendAirJumpRequest()
        {
            return MultiplayerApi.SendToServer(AirJumpChannel, new JObject(), true);
        }

        private static JToken ReceiveAirJumpRequest(uint senderId, JToken _)
        {
            if (!MultiplayerApi.IsRunning || !MultiplayerApi.IsServer)
                return null;

            if (senderId > ushort.MaxValue ||
                !BodiesByPlayerId.TryGetValue((ushort)senderId, out var body) ||
                body == null)
            {
                Plugin.Logger.LogInfo($"[AirJump] player={senderId}, accepted=False, reason=no player body");
                return null;
            }

            if (BodyJumpPatch.TryApplyAirJump(body, predictOnClient: false, out var rejectionReason))
                Plugin.Logger.LogInfo($"[AirJump] player={senderId}, accepted=True");
            else
                Plugin.Logger.LogInfo($"[AirJump] player={senderId}, accepted=False, reason={rejectionReason}");
            return null;
        }

        internal static void BiteInTogether(Body body, Item item)
        {
            if (item == null)
                return;

            if (MultiplayerApi.IsServer)
            {
                if (CanReachBiteItem(body, item))
                    MothFood.TryBite(body, item);
                return;
            }

            var args = new object[] { item, null };
            if (_getSyncInfoByItem?.Invoke(null, args) is not true || args[1] == null ||
                _syncInfoNetworkId?.GetValue(args[1]) is not object networkId ||
                _networkIdValue?.GetValue(networkId) is not ushort itemId)
            {
                Plugin.Logger.LogWarning("[Bite] The item has no network ID");
                return;
            }

            if (!MultiplayerApi.SendToServer(BiteChannel, new JObject { ["itemId"] = itemId }, true))
                Plugin.Logger.LogWarning($"[Bite] Could not send request for item={itemId}");
        }

        private static bool CanReachBiteItem(Body body, Item item)
        {
            return body.GetAllItemsThorough().Contains(item) ||
                _checkItemReach?.Invoke(null, new object[] { item, body, 10f, true }) is true;
        }

        private static JToken ReceiveBiteRequest(uint senderId, JToken payload)
        {
            if (!MultiplayerApi.IsRunning || !MultiplayerApi.IsServer ||
                senderId > ushort.MaxValue ||
                !BodiesByPlayerId.TryGetValue((ushort)senderId, out var body) ||
                body == null || payload is not JObject data ||
                data["itemId"]?.Type != JTokenType.Integer ||
                !ushort.TryParse(data["itemId"].ToString(), out var itemId))
                return null;

            var networkId = _networkIdConstructor.Invoke(new object[] { itemId });
            var args = new object[] { networkId, null };
            if (_getSyncInfoById.Invoke(null, args) is not true || args[1] == null ||
                _syncInfoItem.GetValue(args[1]) is not Item item || item == null ||
                !CanReachBiteItem(body, item))
            {
                Plugin.Logger.LogInfo($"[Bite] player={senderId}, item={itemId}, accepted=False, reason=item unavailable or out of reach");
                return null;
            }

            bool accepted = MothFood.TryBite(body, item);

            if (accepted && _forceCharacterHealth != null && _netBodyType != null)
            {
                var netBody = body.GetComponent(_netBodyType);
                if (netBody != null)
                    _forceCharacterHealth.Invoke(null, new object[] { netBody });
            }

            Plugin.Logger.LogInfo($"[Bite] player={senderId}, item={itemId}, accepted={accepted}");
            return null;
        }

        private static void ApplySelection(ushort id, string characterId)
        {
            if (characterId == MothCharacter.CharacterId)
            {
                CharactersByPlayerId[id] = characterId;
                TryApplyCharacter(id);
                return;
            }

            if (!CharactersByPlayerId.Remove(id)) return;

            if (BodiesByPlayerId.TryGetValue(id, out var body) && body != null)
            {
                var component = body.GetComponent<MothCharacter>();
                if (component != null)
                {
                    UnityEngine.Object.Destroy(component);
                }
            }

            Plugin.Logger.LogInfo($"[Together] Cleared Moth selection: player={id}");
        }

        private static bool TryReadCharacterId(JObject data, out string characterId)
        {
            characterId = null;
            var token = data["characterId"];

            if (token == null)
                return false;

            if (token.Type == JTokenType.Null)
                return true;

            if (token.Type != JTokenType.String)
                return false;

            characterId = (string)token;
            return characterId == MothCharacter.CharacterId;
        }

        private static JObject CaptureCharacterSnapshot()
        {
            var players = new JArray();

            foreach (var entry in CharactersByPlayerId)
            {
                players.Add(new JObject
                {
                    ["playerId"] = entry.Key,
                    ["characterId"] = entry.Value
                });
            }

            Plugin.Logger.LogInfo($"[Together] Character snapshot captured: players={players.Count}");
            return new JObject { ["players"] = players };
        }

        private static void ApplyCharacterSnapshot(JObject snapshot)
        {
            if (snapshot["players"] is not JArray players) return;

            Plugin.Logger.LogInfo($"[Together] Character snapshot received: players={players.Count}");

            foreach (var player in players)
            {
                ReceiveCharacter(player);
            }
        }

        internal static void OnMothRestored(Body body)
        {
            if (!MultiplayerApi.IsRunning || !MultiplayerApi.IsHost) return;

            foreach (var entry in BodiesByPlayerId)
            {
                if (entry.Value == body)
                {
                    PublishRestoredMoth(entry.Key);
                    return;
                }
            }

            PendingRestoredBodies.Add(body);
        }

        private static void PublishRestoredMoth(ushort id)
        {
            ApplySelection(id, MothCharacter.CharacterId);

            var sent = MultiplayerApi.Broadcast(CharacterChannel, new JObject
            {
                ["playerId"] = id,
                ["characterId"] = MothCharacter.CharacterId
            });

            Plugin.Logger.LogInfo($"[Together] Restored Moth published: player={id} sent={sent}");
        }


        private static void RegisterStaminaSyncLogging(Harmony harmony)
        {
            var target = AccessTools.Method(
                "Together.CharacterHealthStateSyncPacket:Apply", new[] { typeof(Body) });

            if (target == null) return;

            harmony.Patch(
                target,
                prefix: new HarmonyMethod(AccessTools.Method(
                    typeof(TogetherCharacterPatch), nameof(BeforeHealthSync))),
                postfix: new HarmonyMethod(AccessTools.Method(
                    typeof(TogetherCharacterPatch), nameof(AfterHealthSync))));
        }

        private static void BeforeHealthSync(Body __0, out float? __state)
        {
            __state = null;

            if (!MultiplayerApi.TryGetLocalBody(out var localBody) || __0 != localBody)
                return;

            __state = __0.stamina;
        }

        private static void AfterHealthSync(Body __0, float? __state)
        {
            if (__state is float before && __0.stamina - before >= 1f)
                Plugin.Logger.LogInfo($"[StaminaSync] {before:F2} -> {__0.stamina:F2}");
        }

        internal static void ResetSession()
        {
            BodiesByPlayerId.Clear();
            CharactersByPlayerId.Clear();
            _hostSelectionSent = false;
        }
    }
}
