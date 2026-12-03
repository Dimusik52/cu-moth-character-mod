using CUCoreLib.Helpers;
using CUCoreLib.Networking;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch]
    internal class MothDietPatch
    {
        private static readonly HashSet<int> BlockedFoodTypes = new() { 1 };
        private static readonly HashSet<string> BlockedItemsIds = new()
        {
            "geofruit",
            "banana",
            "popfruit",
            "frigiantfruit",
            "heatfernsponge",
            "stonefruitopen",
            "mushpear",
            "cactusflesh"
        };

        [HarmonyPatch(typeof(Item), nameof(Item.SetupItems))]
        [HarmonyPostfix]
        [HarmonyAfter("CasualtiesMP")]
        private static void Postfix()
        {
            foreach (string itemId in BlockedItemsIds)
            {
                if (!Item.GlobalItems.TryGetValue(itemId, out var info) ||
                    info.useAction == null)
                    continue;

                var original = info.useAction;
                info.useAction = (body, item) =>
                {
                    var moth = body.GetComponent<MothCharacter>();
                    if (moth == null)
                    {
                        original(body, item);
                        return;
                    }

                    bool previous = moth.RejectCurrentFood;
                    moth.RejectCurrentFood = true;

                    try
                    {
                        original(body, item);
                    }
                    finally
                    {
                        moth.RejectCurrentFood = previous;
                    }
                };
            }

            string[] basicFoliagesIds = { "foliage", "dryfoliage" };

            foreach (string itemId in basicFoliagesIds)
            {
                if (!Item.GlobalItems.TryGetValue(itemId, out var info) ||
                    info.useAction == null)
                    continue;

                var original = info.useAction;
                info.useAction = (body, item) =>
                {
                    var moth = body.GetComponent<MothCharacter>();
                    if (moth == null)
                    {
                        original(body, item);
                        return;
                    }

                    MothFood.TryBite(body, item);
                };
            }
        }

        [HarmonyPatch(typeof(Body), nameof(Body.Eat),
            new[] { typeof(float), typeof(float), typeof(int) })]
        [HarmonyPrefix]
        [HarmonyAfter("CasualtiesMP")]
        private static bool RejectFood(Body __instance, int foodType)
        {
            var moth = __instance.GetComponent<MothCharacter>();
            if (moth == null ||
                (!moth.RejectCurrentFood && !BlockedFoodTypes.Contains(foodType)))
                return true;

            __instance.DropItem(2); // Mouth Slot
            __instance.eatTime = 0.5f;
            __instance.vomiter.Vomit();
            return false;
        }
    }
}
