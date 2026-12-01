using CUCoreLib.Helpers;
using System;
using System.Collections.Generic;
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

        private const string DownTorsoSpriteName = "experimentDownTorso";

        private readonly List<(SpriteRenderer Renderer, Sprite Original, Sprite Replacement)> _replacedSprites = new();

        private void Start()
        {
            var renderers = GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer.sprite != null && renderer.sprite.name == DownTorsoSpriteName)
                .ToArray();

            Plugin.Logger.LogInfo($"[MothVisual] Down torso matches: {renderers.Length}");

            if (renderers.Length == 0) return;

            const string resourceName = "MothCharacterMod.assets.motthew.Body.experimentDownTorso.png";

            using var stream = typeof(MothCharacter).Assembly.GetManifestResourceStream(resourceName);
            if (stream == null )
            {
                Plugin.Logger.LogWarning($"[MothVisual] Missing resource: {resourceName}");
                return;
            }

            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var pngBytes = buffer.ToArray();

            foreach (var renderer in renderers)
            {
                var original = renderer.sprite;
                var pivot = new Vector2(
                    original.pivot.x / original.rect.width,
                    original.pivot.y / original.rect.height);

                var replacement = AssetLoader.LoadSpriteFromBytes(pngBytes, original.pixelsPerUnit, pivot);

                if (replacement == null)
                {
                    Plugin.Logger.LogWarning("[MothVisual] Could not decode down torso PNG");
                    continue;
                }

                _replacedSprites.Add((renderer, original, replacement));
                renderer.sprite = replacement;
            }

            Plugin.Logger.LogInfo($"[MothVisual] Replaced {_replacedSprites.Count} torso sprites");
        }

        private void OnDestroy()
        {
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
    }
}
