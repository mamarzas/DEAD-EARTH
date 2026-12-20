namespace DeadEarth.Online
{
    /// <summary>
    /// Honest offline placeholder for the future online menu entry.
    /// No networking, authentication, matchmaking, or backend is implied.
    /// </summary>
    public static class Availability
    {
        public const string Entry = "ONLINE MULTIPLAYER";
        public const string Status = "COMING SOON";
        public const string Detail =
            "Online play is not available in this build. The single-player campaign works offline.";
    }
}
