namespace RatRpg.Core
{
    // Strings owned by the screens & UX stream. Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        static partial void AddUi()
        {
            Add("set_toasts_all", "알림: 전부", "Notifications: all");
            Add("set_toasts_quiet", "알림: 중요한 것만", "Notifications: important only");
        }
    }
}
