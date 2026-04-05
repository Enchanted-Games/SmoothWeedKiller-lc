using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using SmoothWeedKiller.PatchUtil;
using UnityEngine;

namespace SmoothWeedKiller.Patches;

[HarmonyPatch(typeof(SprayPaintItem))]
public class WeedKillerPatch
{
    [HarmonyPatch(nameof(SprayPaintItem.Start))]
    [HarmonyPostfix]
    static void Start_Postfix(SprayPaintItem __instance)
    {
        if(!__instance.isWeedKillerSprayBottle) return;
        __instance.sprayIntervalSpeed = -0.1f;
    }
    
    [HarmonyPatch(nameof(SprayPaintItem.EquipItem))]
    [HarmonyPostfix]
    static void EquipItem_Postfix(SprayPaintItem __instance)
    {
        if(!__instance.isWeedKillerSprayBottle) return;
        UpdateCapacityMessage(__instance);
    }
    
    [HarmonyPatch(nameof(SprayPaintItem.LateUpdate))]
    [HarmonyPrefix]
    static void ItemActive_LateUpdate(SprayPaintItem __instance)
    {
        if(!__instance.isWeedKillerSprayBottle) return;
        if (__instance.isSpraying)
        {
            UpdateCapacityMessage(__instance);
            SmoothWeedKiller.Logger.LogMessage("sprayCanShakeMeter: " + __instance.sprayCanShakeMeter + ",  sprayInterval: " + __instance.sprayInterval + ",  sprayCanTank: " + __instance.sprayCanTank);
        }
    }

    static void UpdateCapacityMessage(SprayPaintItem __instance)
    {
        int percentage = (int) Math.Floor(__instance.sprayCanTank * 100);
        string capacityStr = percentage <= 0 ? "Empty" : percentage + "%";
        HUDManager.Instance.ChangeControlTip(2, "Capacity : " + capacityStr);
    }
    
    [HarmonyPatch(nameof(SprayPaintItem.LateUpdate))]
    [HarmonyTranspiler]
    static IEnumerable<CodeInstruction> LateUpdate_Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        PatchHelper.LogPatchName(nameof(WeedKillerPatch), nameof(LateUpdate_Transpiler));
        
        var codeMatcher = new CodeMatcher(instructions, generator);

        codeMatcher.MatchForward(
            true,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(SprayPaintItem), nameof(SprayPaintItem.sprayCanShakeMeter))),
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Time), "get_deltaTime")),
            new CodeMatch(OpCodes.Ldc_R4, 2f)
        );

        if (codeMatcher.IsValid)
        {
            PatchHelper.PatchAndLogSurrounding(codeMatcher, matcher =>
            {
                matcher.Set(OpCodes.Ldc_R4, 0.0f);
            });
        }
        else
        {
            SmoothWeedKiller.Logger.LogError("WeedKillerPatch::LateUpdate_Transpiler failed to find code to patch");
        }
        
        return codeMatcher.InstructionEnumeration();
    }
}
