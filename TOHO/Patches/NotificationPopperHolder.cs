using HarmonyLib;

[HarmonyPatch(typeof(NotificationPopper), nameof(NotificationPopper.Awake))]
internal static class NotificationPopperHolder
{
    public static NotificationPopper Instance;
    public static void Prefix(NotificationPopper __instance)
    {
        Instance = __instance;
    }
}