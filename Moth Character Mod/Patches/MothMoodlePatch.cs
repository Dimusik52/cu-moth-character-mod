using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using CUCoreLib.Registries;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch(typeof(Body), "Update")]
    internal class MothMoodlePatch
    {
        private static readonly Lazy<Sprite> SoakedWingsIcon = new(() =>
        {
            var png = MothCharacter.ReadEmbeddedPng("MothCharacterMod.assets.motthew.wings_disabled.png");

            return png == null ? null : AssetLoader.LoadSpriteFromBytes(png);
        });
        [HarmonyPostfix]
        private static void ShowSoakedWings(Body __instance)
        {
            if (!MultiplayerApi.TryGetLocalBody(out var localBody) ||
                __instance != localBody ||
                __instance.GetComponent<MothCharacter>() == null ||
                !MothCharacter.HasSoakedWings(__instance))
                return;

            var icon = SoakedWingsIcon.Value;
            if (icon == null) return;
            MoodleRegistry.AddMoodle(
                intensity: 3,
                icon: icon,
                name: "Soaked Wings",
                description: "Your wings are too wet to double jump or glide.",
                key: "moth.soaked_wings");
        }
    }
}
