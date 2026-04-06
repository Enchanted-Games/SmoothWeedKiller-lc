using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SmoothWeedKiller.PatchUtil;
using UnityEngine;

namespace SmoothWeedKiller.Patches;

[HarmonyPatch(typeof(SprayPaintItem))]
public class WeedKillerPatch
{
    // -- Capacity message --
    
    [HarmonyPatch(nameof(SprayPaintItem.EquipItem))]
    [HarmonyPostfix]
    static void EquipItem_Postfix(SprayPaintItem __instance)
    {
        if(!__instance.isWeedKillerSprayBottle) return;
        UpdateCapacityMessage(__instance);
    }
    
    [HarmonyPatch(nameof(SprayPaintItem.LateUpdate))]
    [HarmonyPrefix]
    static void LateUpdate_Prefix(SprayPaintItem __instance)
    {
        if(!__instance.isWeedKillerSprayBottle) return;
        if (__instance.isSpraying)
        {
            UpdateCapacityMessage(__instance);
            SmoothWeedKiller.Logger.LogDebug("sprayCanShakeMeter: " + __instance.sprayCanShakeMeter + ",  sprayInterval: " + __instance.sprayInterval + ",  sprayCanTank: " + __instance.sprayCanTank);
        }
    }
    
    static void UpdateCapacityMessage(SprayPaintItem __instance)
    {
        int percentage = (int) Math.Floor(__instance.sprayCanTank * 100);
        string capacityStr = percentage <= 0 ? "Empty" : percentage + "%";
        HUDManager.Instance.ChangeControlTip(2, "Capacity : " + capacityStr);
    }

    
    // -- Spraying logic --
    
    [HarmonyPatch(nameof(SprayPaintItem.Start))]
    [HarmonyPostfix]
    static void Start_Postfix(SprayPaintItem __instance)
    {
        if(!__instance.isWeedKillerSprayBottle) return;
        // start with a full shake meter so it can be sprayed on the first left click
        __instance.sprayCanShakeMeter = 1.0f;
    }
    
    [HarmonyPatch(nameof(SprayPaintItem.LateUpdate))]
    [HarmonyTranspiler]
    static IEnumerable<CodeInstruction> LateUpdate_SprayMeter_Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        // IL_03da: ldarg.0      // this
        // IL_03db: ldarg.0      // this
        // IL_03dc: ldfld        float32 SprayPaintItem::sprayCanShakeMeter
        // IL_03e1: call         float32 [UnityEngine.CoreModule]UnityEngine.Time::get_deltaTime()
        // IL_03e6: ldc.r4       2
        // IL_03eb: mul
        // IL_03ec: sub
        // IL_03ed: ldc.r4       0.0
        // IL_03f2: call         float32 [UnityEngine.CoreModule]UnityEngine.Mathf::Max(float32, float32)
        // IL_03f7: stfld        float32 SprayPaintItem::sprayCanShakeMeter
        
        PatchHelper.LogPatchName(nameof(WeedKillerPatch), nameof(LateUpdate_SprayMeter_Transpiler));
        
        var codeMatcher = new CodeMatcher(instructions, generator);

        codeMatcher.MatchForward(
            true,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(SprayPaintItem), nameof(SprayPaintItem.sprayCanShakeMeter))),
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Time), "get_deltaTime")),
            new CodeMatch(OpCodes.Ldc_R4, 2f),
            new CodeMatch(OpCodes.Mul),
            new CodeMatch(OpCodes.Sub),
            new CodeMatch(OpCodes.Ldc_R4, 0.0f),
            new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Mathf), nameof(Mathf.Max), [typeof(float), typeof(float)]))
        );
        // move back up to ldc.r4       2
        codeMatcher.Advance(-4);

        PatchHelper.PatchAndLogSurroundingIfValid(
            codeMatcher,
            matcher =>
            {
                // remove range
                // ldc.r4       2
                // mul
                // sub
                // ldc.r4       0.0
                matcher.RemoveInstructions(4);
                matcher.Set(OpCodes.Call, AccessTools.DeclaredMethod(typeof(WeedKillerModifiers), nameof(WeedKillerModifiers.SprayMeterDecay)));
            },
            "Modify sprayCanShakeMeter field for weed killer",
            7
        );
        
        return codeMatcher.InstructionEnumeration();
    }
    
    
    // -- Plant kill rates --
    
    [HarmonyPatch(nameof(SprayPaintItem.LateUpdate))]
    [HarmonyTranspiler]
    static IEnumerable<CodeInstruction> LateUpdate_CadaverKillRate_Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        // IL_01b7: ldarg.0      // this
        // IL_01b8: ldfld        class CadaverGrowthAI SprayPaintItem::cadaverGrowthAI
        // IL_01bd: ldfld        class BatchAllMeshChildren[] CadaverGrowthAI::plantBatchers
        // IL_01c2: ldarg.0      // this
        // IL_01c3: ldflda       valuetype [netstandard]System.ValueTuple`3<int32, int32, int32> SprayPaintItem::killingCadaverPlant
        // IL_01c8: ldfld        !2/*int32*/ valuetype [netstandard]System.ValueTuple`3<int32, int32, int32>::Item3
        // IL_01cd: ldelem.ref
        // IL_01ce: ldfld        class [netstandard]System.Collections.Generic.List`1<class [netstandard]System.Collections.Generic.List`1<valuetype [UnityEngine.CoreModule]UnityEngine.Matrix4x4>> BatchAllMeshChildren::Batches
        // IL_01d3: ldarg.0      // this
        // IL_01d4: ldflda       valuetype [netstandard]System.ValueTuple`3<int32, int32, int32> SprayPaintItem::killingCadaverPlant
        // IL_01d9: ldfld        !0/*int32*/ valuetype [netstandard]System.ValueTuple`3<int32, int32, int32>::Item1
        // IL_01de: callvirt     instance !0/*class [netstandard]System.Collections.Generic.List`1<valuetype [UnityEngine.CoreModule]UnityEngine.Matrix4x4>*/ class [netstandard]System.Collections.Generic.List`1<class [netstandard]System.Collections.Generic.List`1<valuetype [UnityEngine.CoreModule]UnityEngine.Matrix4x4>>::get_Item(int32)
        // IL_01e3: ldarg.0      // this
        // IL_01e4: ldflda       valuetype [netstandard]System.ValueTuple`3<int32, int32, int32> SprayPaintItem::killingCadaverPlant
        // IL_01e9: ldfld        !1/*int32*/ valuetype [netstandard]System.ValueTuple`3<int32, int32, int32>::Item2
        // IL_01ee: ldloc.0      // matrix4x4_1
        // IL_01ef: ldc.r4       2.2
        
        PatchHelper.LogPatchName(nameof(WeedKillerPatch), nameof(LateUpdate_CadaverKillRate_Transpiler));
        
        var codeMatcher = new CodeMatcher(instructions, generator);

        codeMatcher.MatchForward(
            true,
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(SprayPaintItem), nameof(SprayPaintItem.cadaverGrowthAI))),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(CadaverGrowthAI), nameof(CadaverGrowthAI.plantBatchers))),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(i => i.opcode == OpCodes.Ldflda && ((FieldInfo)i.operand).Name == nameof(SprayPaintItem.killingCadaverPlant)),
            new CodeMatch(i => i.opcode == OpCodes.Ldfld && ((FieldInfo)i.operand).Name == "Item3"),
            new CodeMatch(OpCodes.Ldelem_Ref),
            new CodeMatch(OpCodes.Ldfld),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(i => i.opcode == OpCodes.Ldflda && ((FieldInfo)i.operand).Name == nameof(SprayPaintItem.killingCadaverPlant)),
            new CodeMatch(i => i.opcode == OpCodes.Ldfld && ((FieldInfo)i.operand).Name == "Item1"),
            new CodeMatch(OpCodes.Callvirt),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(i => i.opcode == OpCodes.Ldflda && ((FieldInfo)i.operand).Name == nameof(SprayPaintItem.killingCadaverPlant)),
            new CodeMatch(i => i.opcode == OpCodes.Ldfld && ((FieldInfo)i.operand).Name == "Item2"),
            new CodeMatch(OpCodes.Ldloc_0),
            new CodeMatch(OpCodes.Ldc_R4, 2.2f)
        );

        PatchHelper.PatchAndLogSurroundingIfValid(
            codeMatcher,
            matcher =>
            {
                matcher.Set(OpCodes.Call, AccessTools.DeclaredMethod(typeof(WeedKillerModifiers), nameof(WeedKillerModifiers.GetCadaverKillRate)));
            },
            "Modify cadaver shrink rate"
        );
        
        return codeMatcher.InstructionEnumeration();
    }
}
