using HarmonyLib;
using CUCoreLib.Helpers;
using UnityEngine;
using UnityEngine.UI;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch]
    internal static class WoundViewPatch
    {
        private const string ResourcePrefix = "MothCharacterMod.assets.motthew.WoundView.";
        private static Sprite _headOutline;
        private static Sprite _headMiddle;

        [HarmonyPatch(typeof(WoundView), "Start")]
        [HarmonyPostfix]
        private static void ApplyAfterStart(WoundView __instance)
        {
            ApplyMothHead(__instance);
        }

        [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.ToggleWoundView))]
        [HarmonyPostfix]
        private static void ApplyAfterToggle(PlayerCamera __instance)
        {
            var panel = __instance.woundView;
            if (panel != null && panel.activeInHierarchy)
                ApplyMothHead(panel.GetComponent<WoundView>());
        }

        internal static void RegisterTogether(Harmony harmony)
        {
            var target = AccessTools.Method(
                "Together.PlayerCamera_ToggleWoundView_MultiplayerPatch:SetWoundviewSpeciesSprite",
                new[] { typeof(WoundView), typeof(Body) });
            if (target == null)
                return;

            var postfix = AccessTools.Method(typeof(WoundViewPatch), nameof(ApplyAfterTogetherRefresh));
            harmony.Patch(target, postfix: new HarmonyMethod(postfix));
        }

        private static void ApplyAfterTogetherRefresh(WoundView wv)
        {
            ApplyMothHead(wv);
        }

        private static void ApplyMothHead(WoundView view)
        {
            if (view == null)
                return;

            var body = view.body;
            if (body == null || body.GetComponent<MothCharacter>() == null)
                return;

            var limbs = view.limbImages;
            if (limbs == null || limbs.Length == 0)
                return;

            var outline = limbs[0];
            if (outline == null || outline.transform.childCount == 0)
                return;

            var middle = outline.transform.GetChild(0).GetComponent<Image>();
            if (middle == null)
                return;

            ApplySprite(outline, "headOutline.png", ref _headOutline);
            ApplySprite(middle, "headMiddle.png", ref _headMiddle);
        }

        private static void ApplySprite(Image image, string fileName, ref Sprite replacement)
        {
            if (replacement == null)
            {
                var original = image.sprite;
                if (original == null)
                    return;

                var bytes = MothCharacter.ReadEmbeddedPng(ResourcePrefix + fileName);
                if (bytes == null)
                    return;

                var pivot = new Vector2(
                    original.pivot.x / original.rect.width,
                    original.pivot.y / original.rect.height);
                replacement = AssetLoader.LoadSpriteFromBytes(bytes, original.pixelsPerUnit, pivot);
                if (replacement == null)
                {
                    Plugin.Logger.LogWarning($"[MothWoundView] Could not decode {fileName}");
                    return;
                }
            }

            if (image.sprite == replacement)
                return;

            image.sprite = replacement;
            image.SetNativeSize();
            Plugin.Logger.LogInfo($"[MothWoundView] Applied {fileName}");
        }
    }
}
