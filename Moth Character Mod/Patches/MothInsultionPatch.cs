using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch(typeof(Body), nameof(Body.GetTotalInsulation))]
    internal class MothInsultionPatch
    {
        [HarmonyPostfix]
        private static void AddMothInsultion(Body __instance, ref float __result)
        {
            if (__instance.GetComponent<MothCharacter>() != null) 
                __result += 0.25f;
        }
    }
}
