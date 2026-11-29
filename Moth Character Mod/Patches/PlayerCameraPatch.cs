using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod.Patches
{
    internal class PlayerCameraPatch
    {
        [HarmonyPatch(typeof(PlayerCamera))]
        internal static class CameraPatch
        {
            [HarmonyPatch(nameof(PlayerCamera.SpawnCharacter))]
            [HarmonyPostfix]
            private static void Postfix(UnityEngine.GameObject __result)
            {
                var body = __result.GetComponentInChildren<Body>();
                if (body != null)
                    Plugin.Logger.LogInfo($"Player spawned: charType={body.charType}");
            }
        }
    }
}
