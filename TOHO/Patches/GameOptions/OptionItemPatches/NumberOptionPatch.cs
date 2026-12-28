using HarmonyLib;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.UpdateValue))]
public static class NumberOptionPatch
{
    public static void Postfix(NumberOption __instance)
    {
        if (__instance == null) return;

        foreach (var option in GameSettingMenuPatch.NumberModSettings)
        {
            if (option == null || option.obj == null) continue;

            var number = option.obj.GetComponent<NumberOption>();

            if (number != __instance) continue;

            var suffix = "";
            switch (option.OptionSuffix)
            {
                case NumberOptionSuffixes.Flat:
                    break;
                case NumberOptionSuffixes.Percent:
                    suffix = "%";
                    break;
                case NumberOptionSuffixes.Seconds:
                    suffix = "s";
                    break;
                case NumberOptionSuffixes.Multiplier:
                    suffix = "x";
                    break;
            }
            
            __instance.ValueText.text = $"{__instance.GetFloat()}{suffix}";
            option.SetValue(__instance.GetFloat());
            return;
        }

        foreach (var role in Main.AllRoles)
        {
            if (role.Value == null) continue;

            foreach (var option in role.Value.SubNumberOptions)
            {
                if (option == null || option.obj == null) continue;

                var number = option.obj.GetComponent<NumberOption>();

                if (number != __instance) continue;

                var suffix = "";
                switch (option.OptionSuffix)
                {
                    case NumberOptionSuffixes.Flat:
                        break;
                    case NumberOptionSuffixes.Percent:
                        suffix = "%";
                        break;
                    case NumberOptionSuffixes.Seconds:
                        suffix = "s";
                        break;
                    case NumberOptionSuffixes.Multiplier:
                        suffix = "x";
                        break;
                }
                
                __instance.ValueText.text = $"{__instance.GetFloat()}{suffix}";
                option.SetValue(__instance.GetFloat());
                return;
            }
        }
    }
}