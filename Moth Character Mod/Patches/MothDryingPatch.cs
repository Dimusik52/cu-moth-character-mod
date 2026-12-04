using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch(typeof(Body), "HandleBody")]
    internal static class MothDryingPatch
    {
        private const float DryingMultiplier = 1.5f;

        [HarmonyPrefix]
        private static void BeforeHandleBody(Body __instance, out float __state)
        {
            __state = __instance.wetness;
        }

        [HarmonyPostfix]
        private static void AfterHandleBody(Body __instance, float __state)
        {
            float dried = __state - __instance.wetness;
            if (dried <= 0f || __instance.inWater ||
                __instance.GetComponent<MothCharacter>() == null)
                return;

            __instance.wetness = Mathf.Max(
                0f, __instance.wetness - dried * (DryingMultiplier - 1f));
        }
    }
}
