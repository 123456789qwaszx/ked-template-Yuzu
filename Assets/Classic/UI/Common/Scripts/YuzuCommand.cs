namespace Ked.Samples.UI
{
    // Persisted values. Layout, localized labels and key order may change independently.
    public enum YuzuCommand
    {
        Pin = 0, Customize = 1, Save = 2, Load = 3, QuickSave = 4, QuickLoad = 5,
        Settings = 6, PreviousChoice = 7, PreviousScene = 8, Backlog = 9, PreviousLine = 10,
        Advance = 11, Auto = 12, Skip = 13, NextScene = 14, NextChoice = 15,
        Flowchart = 16, Volume = 17, ReplayVoice = 18, FavoriteVoice = 19,
        HideWindow = 20, Title = 21, Fullscreen = 22, Disabled = 23,
        DirectSave = 24, HoldSkip = 25, LogUp = 26, LogDown = 27, ReverseSkip = 28,
        VoiceList = 29, LeftClick = 30, Minimize = 31, Cancel = 32, RightClick = 33, Resolution = 34
    }
    public static class YuzuCommands
    {
        public static readonly YuzuCommand[] Keyboard =
        {
            YuzuCommand.Save, YuzuCommand.Load, YuzuCommand.DirectSave, YuzuCommand.QuickSave, YuzuCommand.QuickLoad,
            YuzuCommand.Settings, YuzuCommand.Resolution, YuzuCommand.Advance, YuzuCommand.Auto, YuzuCommand.Skip,
            YuzuCommand.HoldSkip, YuzuCommand.NextScene, YuzuCommand.NextChoice, YuzuCommand.Backlog, YuzuCommand.LogUp,
            YuzuCommand.LogDown, YuzuCommand.PreviousLine, YuzuCommand.ReverseSkip, YuzuCommand.PreviousScene, YuzuCommand.PreviousChoice,
            YuzuCommand.Flowchart, YuzuCommand.Title, YuzuCommand.Volume, YuzuCommand.HideWindow, YuzuCommand.ReplayVoice,
            YuzuCommand.FavoriteVoice, YuzuCommand.VoiceList
        };

        public static readonly YuzuCommand[] LegacyKeyboard = { YuzuCommand.Pin, YuzuCommand.Customize, YuzuCommand.Fullscreen };

        public static readonly YuzuCommand[] Mouse =
        {
            YuzuCommand.Save, YuzuCommand.DirectSave, YuzuCommand.Load, YuzuCommand.QuickSave, YuzuCommand.QuickLoad, YuzuCommand.Settings,
            YuzuCommand.PreviousChoice, YuzuCommand.PreviousScene, YuzuCommand.ReverseSkip, YuzuCommand.PreviousLine, YuzuCommand.Backlog, YuzuCommand.Auto,
            YuzuCommand.Skip, YuzuCommand.NextScene, YuzuCommand.NextChoice, YuzuCommand.Flowchart, YuzuCommand.ReplayVoice, YuzuCommand.FavoriteVoice,
            YuzuCommand.VoiceList, YuzuCommand.Title, YuzuCommand.LeftClick, YuzuCommand.Fullscreen, YuzuCommand.Minimize, YuzuCommand.Disabled
        };

        public static readonly YuzuCommand[] PadExtra =
        {
            YuzuCommand.HoldSkip, YuzuCommand.Cancel, YuzuCommand.RightClick,
            YuzuCommand.Volume, YuzuCommand.LogUp, YuzuCommand.LogDown
        };

        // Device slot IDs are persistent. Slots 1, 2 and 3 are the original X, Y and RB.
        public static readonly int[] PadSlots = {8,9,10,11,12,3,1,2,13,14,15,16};
        public static readonly int[] PadButtons = {6,7,8,9,4,5,2,3,0,1,10,11};
        public static readonly string[] PadLabels = {"View","Menu","LS","RS","LB","RB","X","Y","A","B","L2","R2"};

        public static readonly string[] English = {
            "Pin","Customize","Save","Load","Quick save","Quick load","Settings","Previous choice",
            "Previous scene","Backlog","Previous line","Advance / confirm","Auto","Skip","Next scene","Next choice",
            "Flowchart","Volume","Replay voice","Favorite voice","Hide UI","Title screen","Fullscreen","Disabled",
            "Direct save","Hold to skip","Backlog up","Backlog down","Reverse skip","Favorite voices",
            "Left click","Minimize","Back / Esc","Right click","Change resolution"
        };
        public static readonly string[] Korean = {
            "고정","버튼 편집","저장","불러오기","빠른 저장","빠른 로드","설정","이전 선택",
            "이전 장면","대화 기록","한 줄 뒤로","진행 / 확정","자동 진행","스킵 전환","다음 장면","다음 선택",
            "분기표","음량","음성 재생","음성 보관","창 숨김","타이틀","전체 화면","사용 안 함",
            "직접 저장","유지 스킵","기록 위로","기록 아래로","역방향 스킵","보관 음성 목록",
            "왼쪽 클릭","최소화","뒤로 / Esc","오른쪽 클릭","해상도 변경"
        };
    }
}
