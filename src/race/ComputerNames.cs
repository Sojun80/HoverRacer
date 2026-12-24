namespace HoverRacer
{
    /// <summary>What the computer drivers are called.</summary>
    public static class ComputerNames
    {
        private static readonly string[] All = { "NOVA", "BLAZE", "ECHO", "VOLT", "COMET", "ONYX", "ZEPHYR" };

        public static string For(int index) => All[index % All.Length];
    }
}
