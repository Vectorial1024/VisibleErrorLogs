using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;
using Verse.AI.Group;

namespace VisibleErrorLogs
{
    [HarmonyPatch(typeof(Log))]
    [HarmonyPatch(nameof(Log.Error))]
    internal class Transpiler_Log_Error
    {
        internal static MethodInfo PostMessageMethod;

        [HarmonyPrepare]
        public static void DetectPostMessage()
        {
            PostMessageMethod = AccessTools.Method(typeof(Log), "PostMessage");
        }

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> TranspileMethod(IEnumerable<CodeInstruction> instructions)
        {
            /*
             * Patch the method, so that we call a manually-crafted wrapper that wraps over the internal PostMessage method
             * 
             * There is only 1 occurence of PostMessage()
             */
            return new CodeMatcher(instructions)
                .MatchStartForward(
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(Log), "PostMessage"))
                ) // find the call to PostMessage
                .SetOperandAndAdvance(AccessTools.Method(typeof(Transpiler_Log_Error), nameof(PostMessageButForcedDisplay)))
                // finish
                .InstructionEnumeration();
        }

        internal static void PostMessageButForcedDisplay()
        {
            /*
             * Swap out whatever value we started with and replace it with a true, and then restore the value.
             * Thanks to Ludeon for extracting the workflow to a dedicated method, making modification significantly easier.
             * 
             * No risk of race condition because all logging methods are wrapped with a common lock.
             */
            bool tempState = Log.openOnMessage;
            Log.openOnMessage = true;
            PostMessageMethod.Invoke(null, []);
            Log.openOnMessage = tempState;
        }
    }
}
