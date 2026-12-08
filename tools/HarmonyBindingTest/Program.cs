using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;

namespace HarmonyBindingTest
{
    // Stand-ins with the same shapes the mod patches: a property setter named set_text, a
    // two-argument SetText(string, bool) and the eight-argument SetText(string, float…) that TMP's
    // numeric overloads all chain into. NoInlining matters: without it Mono inlines these tiny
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

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void SetText(string sourceText, float a0)
        {
            SetText(sourceText, a0, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void SetText(string sourceText, float a0, float a1, float a2, float a3, float a4, float a5, float a6, float a7)
        {
            // Same brace-walking as TMP_Text, reduced to the cases the test needs.
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < sourceText.Length; i++)
            {
                char c = sourceText[i];
                if (c == '{' && i + 2 < sourceText.Length && sourceText[i + 2] == '}')
                {
                    float[] args = { a0, a1, a2, a3, a4, a5, a6, a7 };
                    int index = sourceText[i + 1] - '0';
                    sb.Append(args[index].ToString("0.##"));
                    i += 2;
                }
                else
                {
                    sb.Append(c);
                }
            }
            current = sb.ToString();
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

    [HarmonyPatch(typeof(FakeText), "SetText", new Type[]
    {
        typeof(string), typeof(float), typeof(float), typeof(float), typeof(float),
        typeof(float), typeof(float), typeof(float), typeof(float)
    })]
    internal static class SetTextFormattedPatch
    {
        private static void Prefix(FakeText __instance, ref string __0)
        {
            __0 = __0.Replace("模组", "Module");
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

            target.SetText("模组 {0}", 12f);
            Check("numeric overload chains into the patched 8-arg form", target.text == "Module 12", target.text);

            target.SetText("模组 {0}", 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f);
            Check("8-arg prefix rewrote the format string", target.text == "Module 1", target.text);

            harmony.UnpatchAll(harmony.Id);
            target.text = "模组";
            Check("UnpatchAll restored the original behaviour", target.text == "模组", target.text);

            Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILURE(S)");
            return failures == 0 ? 0 : 1;
        }
    }
}
