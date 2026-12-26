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
            // redesign R3 "staying nearby" (B places them on the settings card)
            Add("settings_next_monitor", "다른 모니터로", "Next monitor");
            Add("settings_strip_length", "띠 길이", "Strip length");
            Add("settings_strip_length_hint", "띠 양 끝을 끌어 길이를, 띠를 옆으로 끌어 위치를 바꿈", "Drag an end to change the length, drag the strip sideways to move it");
            Add("settings_strip_reset", "전체 폭으로", "Full width");
            Add("settings_hide_capture", "화면 공유에서 숨기기", "Hide from screen sharing");
            Add("settings_hide_capture_hint", "스크린샷·녹화·화면 공유에 안 보임(내 화면엔 그대로)", "Not in screenshots, recordings or screen shares (still on your screen)");
            // shown at startup when save.json was missing or broken and a rotating backup was loaded instead
            Add("save_recovered_title", "세이브 복구", "Save recovered");
            Add("save_recovered_body", "저장 파일이 손상되어 {0} 전 백업에서 불러왔어요.\n그동안의 시간은 오프라인 진행으로 채웠어요.", "The save file was damaged, so the backup from {0} ago was loaded.\nThe time since then counted as offline progress.");
            // autosaves keep failing (full disk, no permission): said once, and once more when it works again (PLAT-15)
            Add("save_failing_title", "저장이 안 되고 있어요", "Saving is failing");
            Add("save_failing_body", "진행이 디스크에 저장되지 않고 있어요.\n디스크 공간이 남았는지, 백신이나 동기화 프로그램이\n세이브 폴더를 막고 있지 않은지 확인해 주세요.\n저장은 계속 다시 시도할게요.",
                "Your progress is not reaching the disk.\nCheck that the disk has free space, and that antivirus or\nsync software is not blocking the save folder.\nThe game keeps trying.");
            Add("save_failing_over", "저장이 다시 잘 돼요", "Saving works again");
            // shown once per build at startup when the folder holds a save from a newer version (PLAT-23)
            Add("save_newer_title", "더 새 버전의 세이브", "A save from a newer version");
            Add("save_newer_body", "더 새 버전에서 만든 세이브가 있어요. 그 파일은 건드리지 않고,\n이 버전의 진행은 따로 저장할게요.\n이어서 하려면 새 버전으로 실행해 주세요.",
                "There is a save here from a newer version of the game.\nIt stays untouched; this version saves separately.\nTo go on with it, run the newer version.");
        }
    }
}
