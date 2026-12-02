using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch]
    internal class BodyJumpPatch
    {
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

            if (vanillaJumped || __instance.grounded || __instance.jumpCooldown > 0f)
                return;

            if (!Input.GetKeyDown(KeyBinds.GetBind("jump")))
                return;

            var moth = __instance.GetComponent<MothCharacter>();
            if (moth == null || moth.AirJumpUsed || __instance.stamina < 3f) 
                return;

            var rb = __instance.rb;

            if (__instance.maxEncumberance <= 0f)
                return;

            float load = __instance.totalEncumberance / __instance.maxEncumberance;

            float multiplier = 1.5f * (1f - Mathf.InverseLerp(0.25f, 1f, load));
            if (multiplier <= 0f) return;

            float boost = __instance.actualJumpSpeed * multiplier;

            rb.AddForce(Vector2.up * (rb.mass * boost), ForceMode2D.Impulse);
            __instance.stamina -= 3f;
            moth.AirJumpUsed = true;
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
