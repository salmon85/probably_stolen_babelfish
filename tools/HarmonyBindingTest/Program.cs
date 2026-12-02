using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace HarmonyBindingTest
{
    // Stand-in with the same shapes the mod patches: a property setter named set_text and a
    // two-argument SetText(string, bool). NoInlining matters: without it Mono inlines these tiny
    // bodies into Main and the detour is never reached, which looks like a binding failure.
    public class FakeText
    {
        private string current;

        public string text
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            get { return current; }
            [MethodImpl(MethodImplOptions.NoInlining)]
            set { current = value; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void SetText(string sourceText, bool syncTextInputBox)
        {
            current = sourceText;
        }
    }

    [HarmonyPatch(typeof(FakeText), "set_text")]
    internal static class SetterPatch
    {
        private static void Prefix(FakeText __instance, ref string __0)
        {
            __0 = "[" + __0 + "]";
        }
    }

    [HarmonyPatch(typeof(FakeText), "SetText", new Type[] { typeof(string), typeof(bool) })]
    internal static class SetTextPatch
    {
        private static void Prefix(FakeText __instance, ref string __0)
        {
            __0 = "<" + __0 + ">";
        }
    }

    internal static class Program
    {
        private static int failures;

        private static void Check(string name, bool ok, string detail = null)
        {
            Console.WriteLine((ok ? "ok   " : "FAIL ") + name + (ok || detail == null ? "" : "  -> " + detail));
            if (!ok) failures++;
        }

        // Run under Mono, which is the runtime the game uses:
        //   mcs -r:<game>/0Harmony.dll Program.cs -out:/tmp/hbt/hbt.exe && mono /tmp/hbt/hbt.exe
        // (Harmony 2.4.2's MonoMod detours do not emit on .NET 8, so `dotnet run` is not a valid check.)
        private static int Main()
        {
            Harmony harmony = new Harmony("test.autotranslate.binding");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Console.WriteLine("patched methods: " + harmony.GetPatchedMethods().Count());

            FakeText target = new FakeText();
            target.text = "模组堆叠升级";
            Check("set_text prefix rewrote the value", target.text == "[模组堆叠升级]", target.text);

            target.SetText("客户需求高亮", true);
            Check("SetText(string,bool) prefix rewrote the value", target.text == "<客户需求高亮>", target.text);

            harmony.UnpatchAll(harmony.Id);
            target.text = "模组";
            Check("UnpatchAll restored the original behaviour", target.text == "模组", target.text);

            Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILURE(S)");
            return failures == 0 ? 0 : 1;
        }
    }
}
