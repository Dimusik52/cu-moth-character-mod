using CUCoreLib.Networking;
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
    internal class BodyGlidePatch
    {
        [HarmonyPatch(typeof(Body), nameof(Body.FixedUpdate))]
        [HarmonyPostfix]
        private static void FixedUpdate(Body __instance)
        {
            var moth = __instance.GetComponent<MothCharacter>();
            if (moth == null)
                return;

            moth.IsGliding = false;

            bool isMultiplayer = MultiplayerApi.IsRunning;
            bool isServer = isMultiplayer && MultiplayerApi.IsServer;
            bool isLocal = MultiplayerApi.TryGetLocalBody(out var localBody)
                && __instance == localBody;

            if (!isLocal && !isServer)
                return;

            bool held;
            if (isLocal)
            {
                held = Input.GetKey(KeyBinds.GetBind("jump"));
                TogetherCharacterPatch.SendGlideInput(moth, held);
            }
            else
            {
                held = moth.WantsToGlide;
            }

            if (!held || __instance.inWater || MothCharacter.HasSoakedWings(__instance) ||
                __instance.grounded ||
                !__instance.standing || __instance.currentClimbable != null)
                return;


            var velocity = __instance.rb.velocity;
            float targetY = -__instance.jumpSpeed * 0.8f;

            float overload = __instance.overEncumberance;
            if (overload > 0.50f) return;

            float costProgress = Mathf.InverseLerp(0.25f, 0.50f, overload);
            float staminaPerSecond = Mathf.Lerp(10f, 20f, costProgress);
            float staminaCost = staminaPerSecond * Time.fixedDeltaTime;
            if (__instance.stamina < staminaCost)
                return;

            if (velocity.y < targetY)
            {
                Plugin.Logger.LogInfo($"[Gliding] vel.y={velocity.y}, targetY={targetY}, stamina={__instance.stamina}, isServer={isServer}, isLocal={isLocal}");

                float gravity = Mathf.Abs(Physics2D.gravity.y * __instance.rb.gravityScale);
                float braking = gravity + 15f;

                velocity.y = Mathf.MoveTowards(
                    velocity.y, targetY, braking * Time.fixedDeltaTime);
                __instance.SetVelocity(velocity);
                if (!isMultiplayer || isServer)
                    __instance.stamina -= staminaCost;
                moth.IsGliding = true;
            }
        }
    }
}
