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
            if (moth == null || __instance.inWater || __instance.grounded ||
                !__instance.standing || __instance.currentClimbable != null) return;

            moth.IsGliding = false;

            if (PlayerCamera.main.body == null || __instance != PlayerCamera.main.body) return;
            if (!Input.GetKey(KeyBinds.GetBind("jump")))
                return;


            var velocity = __instance.rb.velocity;
            float targetY = -__instance.jumpSpeed * 0.8f;

            float staminaCost = 10f * Time.fixedDeltaTime;
            if (__instance.stamina < staminaCost)
                return;

            if (velocity.y < targetY)
            {
                Plugin.Logger.LogInfo($"[Gliding] vel.y={velocity.y}, targetY={targetY}, stamina={__instance.stamina}");

                float gravity = Mathf.Abs(Physics2D.gravity.y * __instance.rb.gravityScale);
                float braking = gravity + 15f;

                velocity.y = Mathf.MoveTowards(
                    velocity.y, targetY, braking * Time.fixedDeltaTime);
                __instance.SetVelocity(velocity);
                __instance.stamina -= staminaCost;
                moth.IsGliding = true;
            }
        }
    }
}
