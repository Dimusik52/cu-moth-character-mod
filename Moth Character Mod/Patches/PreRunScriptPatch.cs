using CUCoreLib.Networking;
using HarmonyLib;
using CUCoreLib.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace MothCharacterMod.Patches
{
    internal class PreRunScriptPatch
    {

        [HarmonyPatch(typeof(PreRunScript))]
        internal static class PreRunPatch
        {
            private const string PortraitResource = "MothCharacterMod.assets.motthew.Head.experimentHead.png";
            private const string OutlineResource = "MothCharacterMod.assets.motthew.testOutline.png";
            private static Sprite _mothPortrait;
            private static Sprite _mothOutline;
            private static bool _mothSelectedInTogether;

            internal static bool MothSelectedInTogether => _mothSelectedInTogether;

            [HarmonyPatch(nameof(PreRunScript.SelectCharacter))]
            [HarmonyPrefix]
            private static void ClearMothSelection()
            {
                _mothSelectedInTogether = false;
            }

            [HarmonyPatch(nameof(PreRunScript.Start))]
            [HarmonyPostfix]
            private static void Postfix(PreRunScript __instance)
            {
                TogetherCharacterPatch.ResetSession();
                _mothSelectedInTogether = false;

                var expieButton = __instance.charImages[0].GetComponent<Button>();

                var mothButton = UnityEngine.Object.Instantiate(expieButton, expieButton.transform.parent);

                mothButton.gameObject.name = "MothButton";
                mothButton.transform.SetAsLastSibling();

                mothButton.onClick = new Button.ButtonClickedEvent();
                mothButton.onClick.AddListener(() =>
                {
                    if (!MultiplayerApi.IsRunning)
                    {
                        __instance.SelectCharacter(3);
                        return;
                    }
                    __instance.SelectCharacter(0);
                    _mothSelectedInTogether = true;
                    __instance.UpdateCharacterText();

                    Plugin.Logger.LogInfo("[Together] Selected Moth using character=0");
                });

                var innerIndex = __instance.charInnerImages[0].transform.GetSiblingIndex();
                var podiumIndex = __instance.charPodiums[0].transform.GetSiblingIndex();

                var outline = mothButton.GetComponent<Image>();
                var portrait = mothButton.transform.GetChild(innerIndex).GetComponent<Image>();
                ApplyMothPortrait(outline, portrait);
                __instance.charImages.Add(outline);
                __instance.charInnerImages.Add(portrait);
                __instance.charPodiums.Add(mothButton.transform.GetChild(podiumIndex).GetComponent<Image>());


                var cards = new[]
                {
                    __instance.charImages[0].rectTransform, // Experiment
                    __instance.charImages[1].rectTransform, // Milky
                    __instance.charImages[2].rectTransform, // Dune
                    (RectTransform)mothButton.transform
                };

                // "Slider" object has size of container from -795 to 795 (pos.x)
                for (int i = 0; i < cards.Length; i++)
                {
                    var position = cards[i].localPosition;
                    position.x = -795f + 530f * i;
                    cards[i].localPosition = position;
                }
            }

            private static void ApplyMothPortrait(Image outline, Image portrait)
            {
                if (_mothPortrait == null || _mothOutline == null)
                {
                    var portraitPng = MothCharacter.ReadEmbeddedPng(PortraitResource);
                    var outlinePng = MothCharacter.ReadEmbeddedPng(OutlineResource);
                    if (portraitPng == null || outlinePng == null)
                        return;

                    _mothPortrait ??= AssetLoader.LoadSpriteFromBytes(portraitPng, 100f);
                    _mothOutline ??= AssetLoader.LoadSpriteFromBytes(outlinePng, 100f);
                    if (_mothPortrait == null || _mothOutline == null)
                    {
                        Plugin.Logger.LogWarning("[MothMenu] Could not decode Moth portrait or outline");
                        return;
                    }
                }

                outline.sprite = _mothOutline;
                outline.preserveAspect = true;
                portrait.sprite = _mothPortrait;
                portrait.preserveAspect = true;

                var outlineRect = outline.rectTransform;
                var availableSize = outlineRect.rect.size;
                var outlinePixels = _mothOutline.rect.size;
                var scale = Mathf.Min(availableSize.x / outlinePixels.x, availableSize.y / outlinePixels.y);
                var center = new Vector2(0.5f, 0.5f);
                var portraitRect = portrait.rectTransform;
                portraitRect.anchorMin = outlineRect.pivot;
                portraitRect.anchorMax = outlineRect.pivot;
                portraitRect.pivot = center;
                portraitRect.sizeDelta = _mothPortrait.rect.size * scale;
                portraitRect.anchoredPosition = Vector2.Scale(outlinePixels * scale, center - outlineRect.pivot);
            }

            [HarmonyPatch(nameof(PreRunScript.UpdateCharacterText))]
            [HarmonyPostfix]
            private static void SetMothCharacterTextInfo(PreRunScript __instance)
            {
                if (GetVisualCharacterIndex() == 3)
                {
                    __instance.charSelectName.text = "[SAW-??] «Moth»";
                    __instance.charSelectNotes.text = """
                        [FAMILY] "Insectoid"
                        [CALLOUT_QUOTE] "Where are we going?.."
                        [SUCCESS_PREDICTION] "0.00253%"
                        [NOTES] "Friendly"
                        """;
                    __instance.charSelectQuirks.text = """
                        [LIGHT_ON_YOUR_FEET] - Jump again in midair or hold Jump to glide. Carrying too much makes both cost more stamina. A heavy overload grounds your glide entirely.
                        [SOAKED_WINGS] - Wet wings can't carry you. You lose your double jump and glide until you dry off, but you dry faster than most.
                        [NIGHT_EYES] - You see better in the dark, and nearby lights seem to reach farther.
                        [CLOTH_EATER] - Some clothing, cloth goods, and foliage make a decent snack. Drag them onto Bite to take a mouthful.
                        [PICKY_STOMACH] - Some foods, including certain fruits and soup, come right back up.
                        [INSULATED] - Your coat slows how quickly you cool down or heat up.
                        [LOW_BLOOD_VOLUME] - You carry just 4.5 litres of blood.
                        [FRAGILE_LIMBS] - Hard landings and collisions do more damage to your arms and legs, making fractures and dislocations more likely.
                        [SLOW_LEARNER] - You gain 20% less STR and INT experience.
                        """;
                    __instance.charSelectStats.text = $""" 
                        [STR] {MothCharacter.StartingSTR}
                        [RES] {MothCharacter.StartingRES}
                        [INT] {MothCharacter.StartingINT}
                        """; // Take stats from MothCharacter.{field}
                }
                    
            }

            [HarmonyPatch("HandleCharacterSelect")]
            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> UseMothUnlock(IEnumerable<CodeInstruction> instructions)
            {
                var getInt = AccessTools.Method(typeof(PlayerPrefs), nameof(PlayerPrefs.GetInt), new[] { typeof(string) });
                var readUnlock = AccessTools.Method(typeof(PreRunPatch), nameof(ReadUnlock));

                var selectedField = AccessTools.Field(typeof(PreRunScript), nameof(PreRunScript.characterSelected));
                var getVisualIndex = AccessTools.Method(typeof(PreRunPatch), nameof(GetVisualCharacterIndex));

                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(getInt))
                    {
                        instruction.operand = readUnlock;
                    }
                    else if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, selectedField))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = getVisualIndex;
                    }

                    yield return instruction;
                }
            }

            private static int ReadUnlock(string key)
            {
                return key == "wonchar2" ? 1 : PlayerPrefs.GetInt(key);
            }

            private static int GetVisualCharacterIndex()
            {
                return _mothSelectedInTogether ? 3 : PreRunScript.characterSelected;
            }

        }
    }
}
