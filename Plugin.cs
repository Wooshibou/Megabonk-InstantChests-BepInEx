using Assets.Scripts.UI.InGame.Rewards;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Utils;
using HarmonyLib;
using Il2CppInterop.Runtime;
using System;
using System.Collections;
using System.Diagnostics.Tracing;
using UnityEngine;

namespace InstantChestsBepIn
{
    [BepInPlugin(GUID, MODNAME, VERSION)]
    public class Plugin : BasePlugin
    {
        public const string
            MODNAME = "InstantChestsBepIn",
            AUTHOR = "Wooshibou",
            GUID = AUTHOR + "_" + MODNAME,
            VERSION = "1.0.0";

        private Harmony _harmony;
        private static ChestWindowUi currentChestWindowUiInstance;
        public static ManualLogSource log;


        public Plugin()
        {
            log = Log;
        }

        public override void Load()
        {
            log.LogInfo($"Loading {MODNAME} v{VERSION} by {AUTHOR}");

            _harmony = new Harmony(GUID);
            _harmony.PatchAll();
        }




                // Prevent the Open button from ever showing
        [HarmonyPatch(typeof(ChestWindowUi), "ShowOpenButton")]
        private static class Patch_ShowOpenButton
        {
            private static bool Prefix() => false;
        }


        // Auto open chest and store instance
        [HarmonyPatch(typeof(ChestWindowUi), "Open", new Type[] { typeof(EEncounter) })]
        private static class Patch_ClickOnOpen
        {
            private static void Postfix(ChestWindowUi __instance)
            {
                // Trigger the "Open" button automatically
                __instance.OpenButton();

                // Store the instance for later use
                currentChestWindowUiInstance = __instance;
            }


        }


        // Skip chest animations and instantly open 
        [HarmonyPatch(typeof(ChestOpening), "OpenChest", new Type[] { typeof(ItemData) })]
        private static class Patch_OpenChest
        {
            private static void Postfix(ChestOpening __instance, ItemData itemData)
            {

                // Skip the animation of the chest, and make the delay between tiers super fast
                __instance.skipped = true; // Equivalent to skipping manually
                __instance.spinning = false; // Don't know if it's useful
                __instance.timeBetweenTiers = 0.01f;

                __instance.StartCoroutine(DelayedOpening(__instance));
            }

            private static IEnumerator DelayedOpening(ChestOpening __instance)
            {
                // Waits for ChestWindowUi.Open() to initialize
                yield return null;

                if (currentChestWindowUiInstance == null)
                {
                    log.LogWarning((object)"ChestWindowUi is null — skipping first chest.");
                    yield break;
                }

                if (__instance.itemData == null)
                {
                    log.LogWarning((object)"ItemData is null — skipping OpeningFinished.");
                    yield break;
                }

                // Adds the item instance to the UI.
                currentChestWindowUiInstance.itemData = __instance.itemData;
                currentChestWindowUiInstance.OpeningFinished(__instance.itemData);
            }

        }


    }
}