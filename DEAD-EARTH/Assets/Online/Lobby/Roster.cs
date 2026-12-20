using System;
using System.Collections.Generic;

namespace DeadEarth.Online
{
    public sealed class Roster
    {
        public string SessionId { get; }
        public uint Revision { get; }
        public IReadOnlyList<Member> Players { get; }
        readonly HashSet<string> ids=new HashSet<string>(StringComparer.Ordinal);
        public bool Contains(string id)=>ids.Contains(id);

        public Roster(string session,uint revision,Member[] players)
        {
            if(!Limits.Id(session)||revision==0||players==null||players.Length==0||players.Length>Limits.MaxLobbySize)
                throw new ArgumentException("Invalid roster header.");
            var copy=(Member[])players.Clone();
            foreach(var p in copy)if(p==null||!ids.Add(p.Id))throw new ArgumentException("Invalid or duplicate member.");
            SessionId=session;Revision=revision;Players=Array.AsReadOnly(copy);
        }
    }
}