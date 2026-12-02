using HarmonyLib;
using CUCoreLib.Helpers;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch]
    internal static class WoundViewPatch
    {
        private const string ResourcePrefix = "MothCharacterMod.assets.motthew.WoundView.";
        private const float HandInwardOffset = 8f;
        private static readonly Dictionary<string, Sprite> SpritesByFile = new();
        private static readonly Dictionary<string, string> LimbFilesBySprite = new(StringComparer.OrdinalIgnoreCase)
        {
            ["thoraxOutline"] = "thoraxOutline.png",
            ["thoraxMiddle"] = "thoraxMiddle.png",
            ["abdomenOutline"] = "abdomenOutline.png",
            ["abdomenMiddle"] = "abdomenMiddle.png",
            ["armOutline"] = "armOutline.png",
            ["armMiddle"] = "armMiddle.png",
            ["forearmOutline"] = "forearmOutline.png",
            ["forearmMiddle"] = "forearmMiddle.png",
            ["handOutline"] = "handOutline.png",
            ["handMiddle"] = "handMiddle.png",
            ["thighOutline"] = "thighOutline.png",
            ["thighMiddle"] = "thighMiddle.png",
            ["crusOutline"] = "crusOutline.png",
            ["crusMiddle"] = "crusMiddle.png",
            ["footOutline"] = "footOutline.png",
            ["footMiddle"] = "footMiddle.png",
        };
        private static readonly ConditionalWeakTable<WoundView, Dictionary<Image, ImageReplacement>>
            ReplacementsByView = new();

        [HarmonyPatch(typeof(WoundView), "Start")]
        [HarmonyPostfix]
        private static void ApplyAfterStart(WoundView __instance)
        {
            ApplyMothSprites(__instance);
        }

        [HarmonyPatch(typeof(PlayerCamera), nameof(PlayerCamera.ToggleWoundView))]
        [HarmonyPostfix]
        private static void ApplyAfterToggle(PlayerCamera __instance)
        {
            var panel = __instance.woundView;
            if (panel != null && panel.activeInHierarchy)
                ApplyMothSprites(panel.GetComponent<WoundView>());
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
            ApplyMothSprites(wv);
        }

        private static void ApplyMothSprites(WoundView view)
        {
            if (view == null)
                return;

            var body = view.body;
            if (body == null || body.GetComponent<MothCharacter>() == null)
            {
                RestoreSprites(view);
                return;
            }

            if (view.speciesText != null)
                view.speciesText.text = "MOTH";

            ApplySprite(view, view.disfiguredImage, "disfiguredExpWound.png");
            ApplySprite(view, view.eyeGoneImage, "eyeGoneExpWound.png");
            ApplySprite(view, view.bothEyesGoneImage, "eyeGoneExpWound.png");

            var limbs = view.limbImages;
            if (limbs == null || limbs.Length == 0)
                return;

            for (var index = 0; index < limbs.Length; index++)
            {
                var outline = limbs[index];
                if (outline == null)
                    continue;

                var middle = outline.transform.childCount > 0
                    ? outline.transform.GetChild(0).GetComponent<Image>()
                    : null;
                if (index == 0)
                {
                    ApplySprite(view, outline, "headOutline.png");
                    ApplySprite(view, middle, "headMiddle.png");
                }
                else
                {
                    ApplyLimbSprite(view, outline, limbs[0]);
                    ApplyLimbSprite(view, middle);
                }
            }
        }

        private static void ApplyLimbSprite(WoundView view, Image image, Image head = null)
        {
            if (image == null || image.sprite == null ||
                !LimbFilesBySprite.TryGetValue(image.sprite.name, out var fileName))
                return;

            var offset = Vector2.zero;
            var rect = image.rectTransform;
            if (fileName == "handOutline.png" && head != null && rect.parent != null)
            {
                var centerX = rect.parent.InverseTransformPoint(head.rectTransform.position).x;
                var delta = centerX - rect.localPosition.x;
                if (!Mathf.Approximately(delta, 0f))
                    offset.x = Mathf.Sign(delta) * HandInwardOffset;
            }

            ApplySprite(view, image, fileName, offset);
        }

        private static void ApplySprite(WoundView view, Image image, string fileName, Vector2 offset = default)
        {
            if (image == null || image.sprite == null)
                return;

            var original = image.sprite;
            if (!SpritesByFile.TryGetValue(fileName, out var replacement))
            {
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

                SpritesByFile.Add(fileName, replacement);
            }

            if (original == replacement)
                return;

            var rect = image.rectTransform;
            var replacements = ReplacementsByView.GetOrCreateValue(view);
            var originalPosition = rect.anchoredPosition;
            if (replacements.TryGetValue(image, out var previous) && originalPosition == previous.AppliedPosition)
                originalPosition = previous.OriginalPosition;

            var appliedPosition = originalPosition + offset;
            replacements[image] = new ImageReplacement(
                original, replacement, rect.anchorMax, rect.sizeDelta, originalPosition, appliedPosition);
            image.sprite = replacement;
            image.SetNativeSize();
            if (offset != Vector2.zero)
                rect.anchoredPosition = appliedPosition;
            Plugin.Logger.LogInfo($"[MothWoundView] Applied {fileName}");
        }

        private static void RestoreSprites(WoundView view)
        {
            if (!ReplacementsByView.TryGetValue(view, out var replacements))
                return;

            foreach (var entry in replacements)
            {
                var image = entry.Key;
                var state = entry.Value;
                if (image == null)
                    continue;

                var rect = image.rectTransform;
                var restorePosition = state.OriginalPosition != state.AppliedPosition &&
                    rect.anchoredPosition == state.AppliedPosition;
                if (image.sprite == state.Replacement)
                {
                    image.sprite = state.Original;
                    rect.anchorMax = state.AnchorMax;
                    rect.sizeDelta = state.SizeDelta;
                }

                if (!restorePosition)
                    continue;

                rect.anchoredPosition = state.OriginalPosition;
            }

            replacements.Clear();
        }

        private readonly struct ImageReplacement
        {
            public ImageReplacement(
                Sprite original, Sprite replacement, Vector2 anchorMax, Vector2 sizeDelta,
                Vector2 originalPosition, Vector2 appliedPosition)
            {
                Original = original;
                Replacement = replacement;
                AnchorMax = anchorMax;
                SizeDelta = sizeDelta;
                OriginalPosition = originalPosition;
                AppliedPosition = appliedPosition;
            }

            public Sprite Original { get; }
            public Sprite Replacement { get; }
            public Vector2 AnchorMax { get; }
            public Vector2 SizeDelta { get; }
            public Vector2 OriginalPosition { get; }
            public Vector2 AppliedPosition { get; }
        }
    }
}
