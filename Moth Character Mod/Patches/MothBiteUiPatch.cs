using CUCoreLib.Networking;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MothCharacterMod.Patches
{
    [HarmonyPatch]
    internal class MothBiteUiPatch
    {
        private static GameObject _biteTarget;

        private static GameObject CreateBiteTarget(PlayerCamera camera)
        {
            var target = new GameObject("MothBiteTarget", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)target.transform;
            rect.SetParent(camera.radialMenu, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(120f, 120f);

            var background = target.GetComponent<Image>();
            background.sprite = camera.radialCircle.sprite;
            background.type = Image.Type.Simple;
            background.preserveAspect = true;
            background.color = new Color(1f, 1f, 1f, 0.4f);
            background.raycastTarget = true;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

            var label = labelObject.GetComponent<TextMeshProUGUI>();
            label.font = camera.radialText.font;
            label.text = "Bite";
            label.fontSize = 18f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            target.SetActive(false);
            return target;
        }

        private static bool CanBiteDraggedItem(PlayerCamera camera)
        {
            return camera.radialOpen &&
               MultiplayerApi.TryGetLocalBody(out var body) &&
               camera.body == body &&
               body.conscious &&
               body.GetComponent<MothCharacter>() != null &&
               camera.dragItem != null &&
               camera.dragItem.condition > 0f &&
               MothFood.TryGetFood(camera.dragItem, out _, out _);
        }

        [HarmonyPatch(typeof(PlayerCamera), "HandleWhileDragging")]
        [HarmonyPostfix]
        private static void UpdateBiteTarget(PlayerCamera __instance, List<RaycastResult> uiCasts)
        {
            if (__instance != PlayerCamera.main)
                return;

            bool show = CanBiteDraggedItem(__instance);

            if (show && _biteTarget == null)
                _biteTarget = CreateBiteTarget(__instance);

            if (_biteTarget != null)
                _biteTarget.SetActive(show);

            if (show && _biteTarget != null)
            {
                bool hovered = uiCasts.Exists(hit => hit.gameObject == _biteTarget);
                _biteTarget.GetComponent<Image>().color = hovered
                    ? new Color(0.4f, 0.4f, 0.4f, 0.9f)
                    : new Color(0f, 0f, 0f, 0.66f);
                var rect = (RectTransform)_biteTarget.transform;
                float distance = __instance.radialCircle.rectTransform.rect.width * 0.5f + 350f;
                float direction = MothSettings.BiteOnLeft ? -1f : 1f;

                rect.anchoredPosition = new Vector2(direction * distance, 0f);
                rect.localScale = Vector3.one * MothSettings.BiteScale;
            }
        }

        [HarmonyPatch(typeof(PlayerCamera), "TryPerformUIActions")]
        [HarmonyPrefix]
        private static bool TryBiteOnDrop(
            PlayerCamera __instance, List<RaycastResult> uiCasts, ref bool __result)
        {
            if (_biteTarget == null || !_biteTarget.activeInHierarchy ||
                !uiCasts.Exists(hit => hit.gameObject == _biteTarget) ||
                !CanBiteDraggedItem(__instance))
                return true;

            if (MultiplayerApi.IsRunning)
                TogetherCharacterPatch.BiteInTogether(__instance.body, __instance.dragItem);
            else
                MothFood.TryBite(__instance.body, __instance.dragItem);

            __result = true;
            return false;
        }
    }
}
