namespace RatRpg.Core
{
    // Strings owned by the platform, build & save stream. Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        static partial void AddPlatform()
        {
            // settings toggle for GameRunner.Borderless (B wires the UI) + hint how to move a frameless window
            Add("settings_window_frame", "창 테두리 보이기", "Show window frame");
            Add("settings_window_frame_hint", "테두리 없이: 빈 곳을 끌거나 Alt+드래그로 창 이동", "Frameless: drag an empty spot or Alt+drag to move");
            // settings toggle for GameRunner.FlashTaskbar (B wires it in the "window" group)
            Add("settings_flash", "작업표시줄 깜빡임", "Taskbar flash");
            Add("settings_flash_hint", "창을 안 보고 있을 때 이주 적기·막힘·엔딩을 알려줌", "Blinks for a good migration, being stuck, or the ending while you look elsewhere");
            // settings toggle for WindowTools.AutoStart (show only if WindowTools.SupportsAutoStart)
            Add("settings_autostart", "Windows 시작 시 실행", "Start with Windows");
            Add("settings_autostart_hint", "로그인하면 자동으로 켜져 작업표시줄 위에 자리 잡음", "Opens by itself when you sign in and settles above the taskbar");
            // shown at startup when save.json was missing or broken and a rotating backup was loaded instead
            Add("save_recovered_title", "세이브 복구", "Save recovered");
            Add("save_recovered_body", "저장 파일이 손상되어 {0} 전 백업에서 불러왔어요.\n그동안의 시간은 오프라인 진행으로 채웠어요.", "The save file was damaged, so the backup from {0} ago was loaded.\nThe time since then counted as offline progress.");
        }
    }
}
