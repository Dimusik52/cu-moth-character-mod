using CUCoreLib.Networking;
using HarmonyLib;
using UnityEngine;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch]
    internal class BodyJumpPatch
    {
        private const float AirJumpStaminaCost = 3f;

        [HarmonyPatch(typeof(Body), nameof(Body.Jump))]
        [HarmonyPrefix]
        private static void Prefix(Body __instance, out float __state)
        {
            __state = __instance.jumpCooldown;
        }

        [HarmonyPatch(typeof(Body), nameof(Body.Jump))]
        [HarmonyPostfix]
        private static void Postfix(Body __instance, float __state)
        {
            bool vanillaJumped = __instance.jumpCooldown > __state;
            if (vanillaJumped)
                return;

            if (!MultiplayerApi.TryGetLocalBody(out var localBody) || __instance != localBody)
                return;

            if (!Input.GetKeyDown(KeyBinds.GetBind("jump")))
                return;

            if (__instance.GetComponent<MothCharacter>() == null) return;

            bool predictOnClient = MultiplayerApi.IsRunning && !MultiplayerApi.IsServer;
            if (!TryApplyAirJump(__instance, predictOnClient, out var reason))
                Plugin.Logger.LogInfo($"[AirJump] Local attempt rejected: {reason}");
        }

        internal static bool TryApplyAirJump(Body body, bool predictOnClient, out string rejectionReason)
        {
            var moth = body.GetComponent<MothCharacter>();
            float staminaCost = AirJumpStaminaCost * (1f + body.overEncumberance);
            rejectionReason = body switch
            {
                _ when moth == null => "missing MothCharacter",
                _ when moth.AirJumpUsed => "air jump already used",
                _ when body.grounded => "grounded",
                _ when body.jumpCooldown > 0.001f => $"jump cooldown ({body.jumpCooldown:F3}s)",
                _ when !body.standing => "not standing",
                _ when !body.conscious => "unconscious",
                _ when !body.movingAllowed => "movement blocked",
                _ when body.forceWalk => "forced to walk",
                _ when body.inWater => "in water",
                _ when MothCharacter.HasSoakedWings(body) => "soaked wings",
                _ when body.currentClimbable != null => "climbing",
                _ when body.stamina < staminaCost => $"insufficient stamina ({body.stamina:F2}/{staminaCost:F2})",
                _ when body.maxEncumberance <= 0f => "carry capacity not available",
                _ when body.rb == null => "missing rigidbody",
                _ => null
            };
            if (rejectionReason != null)
                return false;

            float load = body.totalEncumberance / body.maxEncumberance;
            //float multiplier = 1.5f * (1f - Mathf.InverseLerp(0.25f, 1f, load));
            float boost = body.actualJumpSpeed * 1.5f;
            if (boost <= 0f)
            {
                rejectionReason = $"no upward boost (load={load:P0}, boost={boost:F2})";
                return false;
            }

            if (predictOnClient && !TogetherCharacterPatch.SendAirJumpRequest())
            {
                rejectionReason = "request could not be sent";
                return false;
            }

            var rb = body.rb;
            rb.AddForce(Vector2.up * (rb.mass * boost), ForceMode2D.Impulse);
            moth.AirJumpUsed = true;

            if (!predictOnClient)
                body.stamina -= staminaCost;

            Plugin.Logger.LogInfo($"[AirJump] predicted={predictOnClient}, boost={boost:F2}, stamina={body.stamina:F2}");
            return true;
        }

        [HarmonyPatch(typeof(Body), nameof(Body.HandleGroundedState))]
        [HarmonyPostfix]
        private static void ResetAirJumpOnGround(Body __instance)
        {
            if (!__instance.grounded)
                return;

            var moth = __instance.GetComponent<MothCharacter>();
            if (moth != null)
                moth.AirJumpUsed = false;
        }
    }
}
