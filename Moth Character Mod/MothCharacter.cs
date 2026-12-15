using CUCoreLib.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MothCharacterMod
{
    internal class MothCharacter : MonoBehaviour
    {
        public const string CharacterId = "moth";

        internal bool AirJumpUsed {  get; set; }
        internal bool IsGliding { get; set; }
        internal bool WantsToGlide { get; set; }
        internal bool LastSentGlideHeld { get; set; }
        internal bool RejectCurrentFood { get; set; }

        internal const int StartingSTR = 9;
        internal const int StartingRES = 6;
        internal const int StartingINT = 9;

        private const float StrengthGainMultiplier = 0.8f;
        private const float IntelligenceGainMultiplier = 0.8f;
        private const float BloodVolumeScale = 0.9f;

        private static readonly string[] BodySpriteNames =
        {
            "experimentCrus",
            "experimentDownArm",
            "experimentDownTorso",
            "experimentFoot",
            "experimentHandB",
            "experimentHandF",
            "experimentTail",
            "experimentThigh",
            "experimentUpArm",
            "experimentUpTorso",
        };

        private readonly List<(SpriteRenderer Renderer, Sprite Original, Sprite Replacement)> _replacedSprites = new();

        private readonly Dictionary<Sprite, Sprite> _headReplacements = new();

        private FacialExpression _face;
        private float? _originalBloodScale;
        private Sprite _originalHead;
        private Sprite _originalHeadMouth;
        private Sprite _originalHeadMouthHalf;
        private Eye[] _originalEyes;
        private Sprite[] _originalDisfiguredHead;
        private Sprite[] _originalDisfiguredHeadHeal;
        private Sprite _originalEyesGone;
        private Sprite _originalEyesGoneHealed;
        private Sprite _originalNoseBleed;

        private const float SoakedWingsThreshold = 45f;

        private void Start()
        {
            var body = GetComponent<Body>();

            body.skills.STRGainMult = StrengthGainMultiplier;
            body.skills.INTGainMult = IntelligenceGainMultiplier;
            _originalBloodScale = body.bloodScale;
            body.bloodScale = BloodVolumeScale;

            var furColors = new Gradient();
            furColors.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(194, 194, 194, 255), 0f),
                    new GradientColorKey(new Color32(218, 218, 218, 255), 0.5f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f),
                });

            body.furColors = furColors;

            var renderersBySprite = GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer.sprite != null)
                .ToLookup(renderer => renderer.sprite.name);

            foreach (var spriteName in BodySpriteNames)
            {
                var renderers = renderersBySprite[spriteName];
                if (!renderers.Any()) continue;

                var resourceName = $"MothCharacterMod.assets.motthew.Body.{spriteName}.png";
                var pngBytes = ReadEmbeddedPng(resourceName);
                if (pngBytes == null) continue;

                foreach (var renderer in renderers)
                {
                    var original = renderer.sprite;
                    var pivot = new Vector2(
                        original.pivot.x / original.rect.width,
                        original.pivot.y / original.rect.height);

                    var replacement = AssetLoader.LoadSpriteFromBytes(pngBytes, original.pixelsPerUnit, pivot);

                    if (replacement == null)
                    {
                        Plugin.Logger.LogWarning($"[MothVisual] Could not decode {spriteName} PNG");
                        continue;
                    }

                    _replacedSprites.Add((renderer, original, replacement));
                    renderer.sprite = replacement;
                }
            }

            Plugin.Logger.LogInfo($"[MothVisual] Replaced {_replacedSprites.Count} torso sprites");

            var facialExpression = GetComponentInChildren<FacialExpression>(true);
            if (facialExpression == null) return;

            _face = facialExpression;
            _originalHead = _face.defaultHead;
            _originalHeadMouth = _face.defaultHeadMouth;
            _originalHeadMouthHalf = _face.defaultHeadMouthHalf;
            

            _face.defaultHead = ReplaceHeadSprite(_originalHead);
            _face.defaultHeadMouth = ReplaceHeadSprite(_originalHeadMouth);
            _face.defaultHeadMouthHalf = ReplaceHeadSprite(_originalHeadMouthHalf);

            

            Plugin.Logger.LogInfo($"[MothVisual] Found facialExpression: defaultHead={facialExpression.defaultHead}," +
                $" defaultHeadMouth={facialExpression.defaultHeadMouth}, defaultHeadMouthHalf={facialExpression.defaultHeadMouthHalf}");

            var eyeList = _face.eyeList;
            if (eyeList != null)
            {
                _originalEyes = eyeList.ToArray();

                for (int i = 0; i < eyeList.Count; i++)
                {
                    var eye = eyeList[i];
                    eye.front = ReplaceHeadSprite(eye.front);
                    eye.back = ReplaceHeadSprite(eye.back);
                    eyeList[i] = eye;
                }
            }

            _originalDisfiguredHead = ReplaceHeadFrames(_face.disfiguredHead);
            _originalDisfiguredHeadHeal = ReplaceHeadFrames(_face.disfiguredHeadHeal);

            _originalEyesGone = _face.eyesGone;
            _originalEyesGoneHealed = _face.eyesGoneHealed;
            _face.eyesGone = ReplaceHeadSprite(_face.eyesGone);
            _face.eyesGoneHealed = ReplaceHeadSprite(_face.eyesGoneHealed);

            var nosebleed = _face.nosebleedSprite;
            if (nosebleed != null)
            {
                _originalNoseBleed = nosebleed.sprite;
                nosebleed.sprite = ReplaceHeadSprite(_originalNoseBleed);
            }
        }

        private void OnDestroy()
        {
            if (_originalBloodScale.HasValue && TryGetComponent<Body>(out var body))
                body.bloodScale = _originalBloodScale.Value;

            if (_face != null)
            {
                _face.defaultHead = RestoreHeadSprite(_face.defaultHead, _originalHead);
                _face.defaultHeadMouth = RestoreHeadSprite(_face.defaultHeadMouth, _originalHeadMouth);
                _face.defaultHeadMouthHalf = RestoreHeadSprite(_face.defaultHeadMouthHalf, _originalHeadMouthHalf);

                var eyeList = _face.eyeList;
                if (eyeList != null && _originalEyes != null)
                {
                    int count = Math.Min(eyeList.Count, _originalEyes.Length);
                    for (int i = 0; i < count; i++)
                    {
                        var eye = eyeList[i];
                        eye.front = RestoreHeadSprite(eye.front, _originalEyes[i].front);
                        eye.back = RestoreHeadSprite(eye.back, _originalEyes[i].back);
                        eyeList[i] = eye;
                    }
                }

                RestoreHeadFrames(_face.disfiguredHead, _originalDisfiguredHead);
                RestoreHeadFrames(_face.disfiguredHeadHeal, _originalDisfiguredHeadHeal);

                _face.eyesGone = RestoreHeadSprite(_face.eyesGone, _originalEyesGone);
                _face.eyesGoneHealed = RestoreHeadSprite(_face.eyesGoneHealed, _originalEyesGoneHealed);

                var nosebleed = _face.nosebleedSprite;
                if (nosebleed != null)
                    nosebleed.sprite = RestoreHeadSprite(nosebleed.sprite, _originalNoseBleed);
            }

            foreach (var replacement in _headReplacements.Values)
            {
                var texture = replacement.texture;
                Destroy(replacement);
                Destroy(texture);
            }

            _headReplacements.Clear();

            foreach (var (renderer, original, replacement) in _replacedSprites)
            {
                if (renderer != null && renderer.sprite == replacement)
                {
                    renderer.sprite = original;
                }

                var texture = replacement.texture;
                Destroy(replacement);
                Destroy(texture);
            }
        }

        internal static byte[] ReadEmbeddedPng(string resourceName)
        {
            using var stream = typeof(MothCharacter).Assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                Plugin.Logger.LogWarning($"[MothVisual] Missing resource: {resourceName}");
                return null;
            }

            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var pngBytes = buffer.ToArray();

            return pngBytes;
        }

        internal static bool HasSoakedWings(Body body)
        {
            return body.wetness > SoakedWingsThreshold;
        }

        internal static void ApplyStartingSkills(Body body)
        {
            var skills = body.skills;

            skills.STR = StartingSTR;
            skills.RES = StartingRES;
            skills.INT = StartingINT;

            skills.UpdateExpBoundaries();

            skills.expSTR = skills.minSTR;
            skills.expRES = skills.minRES;
            skills.expINT = skills.minINT;
        }

        private Sprite ReplaceHeadSprite(Sprite original)
        {
            if (original == null) return original;

            if (_headReplacements.TryGetValue(original, out var cached)) return cached;

            var resourceName = $"MothCharacterMod.assets.motthew.Head.{original.name}.png";
            var pngBytes = ReadEmbeddedPng(resourceName);
            if (pngBytes == null) return original;

            var pivot = new Vector2(
                original.pivot.x / original.rect.width,
                original.pivot.y / original.rect.height);

            var replacement = AssetLoader.LoadSpriteFromBytes(
                pngBytes, original.pixelsPerUnit, pivot);

            if (replacement == null)
            {
                Plugin.Logger.LogInfo($"[MothVisual] Could not decode {resourceName}");
                return original;
            }

            _headReplacements.Add(original, replacement);
            return replacement;
        }

        private Sprite RestoreHeadSprite(Sprite current, Sprite original)
        {
            if (original != null &&
                _headReplacements.TryGetValue(original, out var replacement) &&
                current == replacement)
            {
                return original;
            }

            return current;
        }

        private Sprite[] ReplaceHeadFrames(Sprite[] frames)
        {
            if (frames == null)
                return null;

            var originals = frames.ToArray();

            for (int i = 0; i < frames.Length; i++)
                frames[i] = ReplaceHeadSprite(frames[i]);

            return originals;
        }

        private void RestoreHeadFrames(Sprite[] frames, Sprite[] originals)
        {
            if (frames == null || originals == null)
                return;

            int count = Math.Min(frames.Length, originals.Length);
            for (int i = 0; i < count; i++)
                frames[i] = RestoreHeadSprite(frames[i], originals[i]);
        }
    }
}
