using BepInEx.Logging;
using CUCoreLib.Data;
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
    internal class PlayerCameraPatch
    {
        [HarmonyPatch(typeof(PlayerCamera))]
        internal static class CameraPatch
        {
            [HarmonyPatch(nameof(PlayerCamera.SpawnCharacter))]
            [HarmonyPostfix]
            private static void Postfix(GameObject __result, bool __state)
            {
                var body = __result.GetComponentInChildren<Body>();
                if (body != null)
                {
                    Plugin.Logger.LogInfo($"Player spawned: charType={body.charType}");
                    if (__state && body.charType == 0)
                    {
                        if (body.GetComponent<MothCharacter>() == null)
                        {
                            MothCharacter character = body.gameObject.AddComponent<MothCharacter>();
                            if (!SaveSystem.loadedRun && !MultiplayerApi.IsRunning)
                                MothCharacter.ApplyStartingSkills(body);
                            Plugin.Logger.LogInfo($"Assigned characterId={MothCharacter.CharacterId}");
                        }
                    }
                }
            }

            [HarmonyPatch(nameof(PlayerCamera.SpawnCharacter))]
            [HarmonyPrefix]
            private static void UseExperimentBody(ref int chr, out bool __state)
            {
                __state = chr == 3;
                if (__state) chr = 0;
            }
        }
    }
}
