using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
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
            [HarmonyPatch(nameof(PreRunScript.Start))]
            [HarmonyPostfix]
            private static void Postfix(PreRunScript __instance)
            {

                var expieButton = __instance.charImages[0].GetComponent<Button>();

                var mothButton = UnityEngine.Object.Instantiate(expieButton, expieButton.transform.parent);

                mothButton.gameObject.name = "MothButton";
                mothButton.transform.SetAsLastSibling();

                mothButton.onClick = new Button.ButtonClickedEvent();
                mothButton.onClick.AddListener(() =>
                {
                    __instance.SelectCharacter(3);
                });

                var innerIndex = __instance.charInnerImages[0].transform.GetSiblingIndex();
                var podiumIndex = __instance.charPodiums[0].transform.GetSiblingIndex();

                __instance.charImages.Add(mothButton.GetComponent<Image>());
                __instance.charInnerImages.Add(mothButton.transform.GetChild(innerIndex).GetComponent<Image>());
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

            [HarmonyPatch(nameof(PreRunScript.UpdateCharacterText))]
            [HarmonyPostfix]
            private static void SetMothCharacterTextInfo(PreRunScript __instance)
            {
                if (PreRunScript.characterSelected == 3)
                    __instance.charSelectName.text = "[SAW-??] «Moth»";
            }

            [HarmonyPatch("HandleCharacterSelect")]
            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> UseMothUnlock(IEnumerable<CodeInstruction> instructions)
            {
                var getInt = AccessTools.Method(typeof(PlayerPrefs), nameof(PlayerPrefs.GetInt), new[] { typeof(string) });
                var readUnlock = AccessTools.Method(typeof(PreRunPatch), nameof(ReadUnlock));

                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(getInt))
                    {
                        instruction.operand = readUnlock;
                    }

                    yield return instruction;
                }
            }

            private static int ReadUnlock(string key)
            {
                return key == "wonchar2" ? 1 : PlayerPrefs.GetInt(key);
            }

        }
    }
}
