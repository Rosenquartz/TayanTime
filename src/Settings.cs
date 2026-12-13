namespace TayanTime
{
    // Baked-in defaults. Loading and saving settings.txt comes in milestone 3.
    static class Defaults
    {
        public static readonly string[] Times = new string[]
        {
            "18:00", "19:00", "20:00", "21:00", "21:30", "22:00", "22:30",
            "23:00", "23:30", "00:00", "00:30", "01:00", "01:30", "02:00"
        };

        public const string Message =
            "과도한 컴퓨터 사용은 정상적인 일상 생활에 지장을 줄 수 있습니다.\n" +
            "현재 시각은 {time}입니다.\n" +
            "잠시 휴식을 취하세요.";
    }
}
