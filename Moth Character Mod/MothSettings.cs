using CUCoreLib.Data;
using CUCoreLib.Registries;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MothCharacterMod
{
    internal class MothSettings
    {
        internal const string BiteOnLeftId = Plugin.ModGUID + ".bite_on_left";
        internal const string BiteScaleId = Plugin.ModGUID + ".bite_scale";

        internal static bool BiteOnLeft {  get; private set; } = true;
        internal static float BiteScale { get; private set; } = 1f;

        internal static void Register()
        {
            ModOptionsRegistry.Register(ModOptionDefinition.Bool(
                BiteOnLeftId, "Bite on the left",
                "Place the Bite button on the left side of the inventory",
                "MothCharMod", true, value => BiteOnLeft = value));

            ModOptionsRegistry.Register(ModOptionDefinition.Float(
                BiteScaleId, "Bite button size",
                "Scale the Bite button and its drop area.",
                "MothCharMod", 1f, 0.75f, 1.5f, value => BiteScale = value, value => $"{Mathf.RoundToInt(value * 100f)}%"));
        }

        [HarmonyPatch(typeof(ModOptionsRegistry), "ApplyOptionValue")]
        internal static class MothLocalSettingsPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(ModOptionDefinition option)
            {
                return option.Id != MothSettings.BiteOnLeftId &&
                       option.Id != MothSettings.BiteScaleId;
            }
        }
    }
}
