// CORE-09: a save string nested absurdly deep is refused, not parsed (100,000 levels overflow the stack and kill the process:
// that cannot be put in a test, so this one uses a depth the parser still survives today).
// Failed before the fix (5,000 nested arrays parse fine and a state comes back); passes with a depth limit (256; Save_ModestNesting wants 200 to load).
using System;
using System.Text;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Core09Tests
    {
        [Test] public static void DeeplyNestedSave_IsRejected()
        {
            string deep = "{\"x\":" + new string('[', 5000) + new string(']', 5000) + "}";
            var st = SaveCodec.FromShareString(SaveCodec.SharePrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(deep)));
            A.True(st == null, "a save with 5,000 nested arrays was accepted");
        }

        [Test] public static void SaveThatIsNotAnObject_ThrowsFormatException()
        {
            foreach (var text in new[] { "null", "[]", "5", "\"x\"" })
            {
                string kind = "none";
                try { SaveCodec.Deserialize(text); } catch (Exception e) { kind = e.GetType().Name; }
                A.Eq("FormatException", kind, "Deserialize(" + text + ") threw");
            }
        }
    }
}
