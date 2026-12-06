using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;

namespace MothCharacterMod.Patches;

[HarmonyPatch(typeof(Limb), nameof(Limb.ImpactDamage))]
internal static class MothImpactDamagePatch
{
    private const float LimbImpactMultiplier = 1.08f;

    [HarmonyTranspiler]
    [HarmonyAfter("CasualtiesMP")]
    private static IEnumerable<CodeInstruction> UseMothImpactForce(
        IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var code = instructions.ToList();
        var jumpSpeed = AccessTools.Field(typeof(Body), nameof(Body.jumpSpeed));
        var injuryForceLoads = new List<CodeInstruction>();

        for (int i = 0; i + 4 < code.Count; i++)
        {
            if (code[i].opcode != OpCodes.Ldarg_1)
                continue;

            // These loads feed muscle and skin damage, dislocations, and fractures.
            if (code[i + 1].LoadsConstant(0.33f) ||
                (code[i + 3].LoadsField(jumpSpeed) &&
                 (code[i + 4].LoadsConstant(3.5) || code[i + 4].LoadsConstant(4.0))))
                injuryForceLoads.Add(code[i]);
        }

        if (injuryForceLoads.Count != 4)
        {
            Plugin.Logger.LogWarning("[MothImpact] Could not locate all four limb injury calculations");
            return code;
        }

        // Keep the method argument intact for Together's impact packet.
        var injuryForce = generator.DeclareLocal(typeof(float));
        foreach (var instruction in injuryForceLoads)
        {
            instruction.opcode = OpCodes.Ldloc;
            instruction.operand = injuryForce;
        }

        code.InsertRange(0, new[]
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(MothImpactDamagePatch), nameof(GetInjuryForce))),
            new CodeInstruction(OpCodes.Stloc, injuryForce)
        });

        return code;
    }

    private static float GetInjuryForce(Limb limb, float force)
    {
        var body = limb.body;
        if ((limb.isArm || limb.isLegLimb) && body != null &&
            body.GetComponent<MothCharacter>() != null)
            return force * LimbImpactMultiplier;

        return force;
    }
}
