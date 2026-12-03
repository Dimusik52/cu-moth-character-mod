using CUCoreLib.Networking;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch(typeof(PlayerCamera), "HandleScreenShaders")]
    internal class MothVisionPatch
    {
        private const float NightVisionAmount = 0.1f;
        private const float PosterizeSteps = 800f;

        [HarmonyPostfix]
        [HarmonyBefore("CasualtiesMP")]
        private static void Postfix(PlayerCamera __instance)
        {
            if (!MultiplayerApi.TryGetLocalBody(out var body) ||
                __instance.body != body || body.GetComponent<MothCharacter>() == null) return;

            var material = __instance.mainScreenPass;
            if (material == null) return;

            if (material.HasFloat("_NightVisAmout"))
                material.SetFloat("_NightVisAmout", NightVisionAmount);

            if (material.HasFloat("_PosterizeSteps"))
                material.SetFloat("_PosterizeSteps", PosterizeSteps);
        }
    }
}
