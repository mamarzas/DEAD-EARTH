namespace DeadEarth.Online
{
    public enum ConnectionState { Unavailable, Offline, Connecting, Lobby, Searching, Match, Lost, Closed }
    public enum DisconnectReason { None, UserExit, Rejected, Timeout, TransportLoss, UnsupportedProtocol }

    public static class Limits
    {
        public const int MaxLobbySize = 16;
        public const int Protocol = 1;
        public static bool Id(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length>64)return false;
            foreach(char c in id)
                if(!(c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9'||c=='_'||c=='-'))return false;
            return true;
        }
        public static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
    }
}