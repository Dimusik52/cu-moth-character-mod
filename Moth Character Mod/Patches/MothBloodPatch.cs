using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch(typeof(Body), "Update")]
    internal class MothBloodPatch
    {
        private const float MaxBloodVolume = 80f;

        [HarmonyPostfix]
        [HarmonyAfter("CasualtiesMP")]
        private static void CapBloodVolume(Body __instance)
        {
            if (__instance.bloodVolume > MaxBloodVolume && 
                __instance.GetComponent<MothCharacter>() != null)
            {
                __instance.bloodVolume = MaxBloodVolume;
            }
        }
    }
}
