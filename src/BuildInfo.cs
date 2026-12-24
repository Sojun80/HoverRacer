namespace HoverRacer
{
    /// <summary>
    /// Which build this is, shown small in the bottom left. tools/build.sh writes the
    /// number into the copy it exports; in the repository it stays "dev".
    /// </summary>
    public static class BuildInfo
    {
        public const string Number = "dev";
    }
}
