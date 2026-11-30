using CUCoreLib.Saving;
using MothCharacterMod.Patches;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MothCharacterMod
{
    internal sealed class MothCharacterSaveProvider : IBodySaveProvider
    {
        public JToken Capture(Body body)
        {
            if (body.GetComponent<MothCharacter>())
            {
                return new JObject { ["characterId"] = MothCharacter.CharacterId };
            }
            return new JObject();
        }

        public int GetVersion() => 1;

        public void Restore(Body body, JToken payload, int version, SaveRestoreContext context)
        {
            if (version != 1 || body == null || body.charType != 0)
                return;
            if (!(payload is JObject data))
                return;

            string characterId = (string)data["characterId"];
            if (characterId != MothCharacter.CharacterId)
                return;
            if (body.GetComponent<MothCharacter>() != null)
                return;
            body.gameObject.AddComponent<MothCharacter>();
            TogetherCharacterPatch.OnMothRestored(body);
            Plugin.Logger.LogInfo($"Restored characterId={characterId}");
        }
    }
}
