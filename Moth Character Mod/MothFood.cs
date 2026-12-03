using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MothCharacterMod
{
    internal class MothFood
    {
        private static readonly Dictionary<string, (float TotalHunger, float? PortionsOverride)> FoodById = new()
        {
            ["canvas"] = (8f, null),
            ["tornshirt"] = (30f, 2f),
            ["scarf"] = (40f, 4f),
            ["balaclava"] = (30f, null),
            ["armwarmers"] = (30f, 2f),
            ["limbwraps"] = (28.8f, 2f),
            ["hoodie"] = (30f, null),
            ["rope"] = (4f, 2f),
            ["rippeddressing"] = (8f, 1f),
            ["bandage"] = (16f, 10f),
            ["bigpack"] = (48f, 5f),
            ["smallpack"] = (40f, 5f),
            ["brokenbag"] = (40f, 5f),
            ["duffelbag"] = (44f, 5f),
            ["folliagebag"] = (20f, 2f),
            ["slingbag"] = (28f, 4f)
        };

        internal static bool TryGetFood(Item item, out float portions, out float totalHunger)
        {
            portions = 0f;
            totalHunger = 0f;

            if (item == null)
                return false;

            var qualities = item.Stats?.qualities;

            if (FoodById.TryGetValue(item.id, out var food))
            {
                float count = food.PortionsOverride
                    ?? qualities?.Find(q => q.id == "rippable")?.amount
                    ?? 0f;

                if (count <= 0f)
                    return false;

                portions = count;
                totalHunger = food.TotalHunger;
                return true;
            }

            var foliage = qualities?.Find(q => q.id == "foliage");
            if (foliage == null || foliage.amount <= 0f)
                return false;

            portions = foliage.amount;
            totalHunger = 2f;
            return true;
        }

        internal static bool TryBite(Body body, Item item)
        {
            if (body == null || !body.conscious ||
                body.GetComponent<MothCharacter>() == null ||
                item == null || item.condition <= 0f ||
                !TryGetFood(item, out var portions, out var totalHunger))
                return false;

            float before = item.condition;
            float eaten = Mathf.Min(before, 1f / portions);
            float hungerGain = totalHunger * eaten;

            item.SetCondition(before - eaten);
            body.Eat(hungerGain, weightGain: 0f, foodType: 0);

            Plugin.Logger.LogInfo($"[MothFood] Ate {item.id}: condition={before:F2} -> {item.condition:F2}, " +
                $"hungerGain={hungerGain:F2}");
            return true;
        }
    }
}
