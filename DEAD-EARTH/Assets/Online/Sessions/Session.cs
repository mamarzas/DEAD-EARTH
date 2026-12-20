using System;
using System.Collections.Generic;

namespace DeadEarth.Online
{
    // Pure reducer. A future adapter dispatches authenticated responses on one thread.
    // No state in this object is persisted or shared with the campaign.
    public sealed class Session
    {
        public ConnectionState State {get;private set;}
        public DisconnectReason LastError {get;private set;}
        public string Identity {get;private set;}
        public string MatchId {get;private set;}
        public Roster Lobby {get;private set;}
        public ulong LastTick {get;private set;}
        public uint Epoch {get;private set;}
        readonly HashSet<string> frameIds=new HashSet<string>(StringComparer.Ordinal);

        public Session(bool transportInstalled=false) => State=transportInstalled?ConnectionState.Offline:ConnectionState.Unavailable;

        public bool Begin()
        {
            if(State!=ConnectionState.Offline && State!=ConnectionState.Lost)return false;
            Epoch++;LastError=DisconnectReason.None;State=ConnectionState.Connecting;return true;
        }
        public bool Joined(uint epoch,Member identity,Roster roster)
        {
            if(epoch!=Epoch||State!=ConnectionState.Connecting||identity==null||roster==null||!roster.Contains(identity.Id))return false;
            Identity=identity.Id;Lobby=roster;State=ConnectionState.Lobby;return true;
        }
        public bool Refresh(uint epoch,Roster roster)
        {
            if(epoch!=Epoch||Lobby==null||roster==null||roster.SessionId!=Lobby.SessionId||roster.Revision<=Lobby.Revision)return false;
            if(!roster.Contains(Identity)){Close(DisconnectReason.Rejected);return false;}
            Lobby=roster;return true;
        }
        public bool Searching(uint epoch)
        {
            if(epoch!=Epoch||State!=ConnectionState.Lobby)return false;
            State=ConnectionState.Searching;return true;
        }
        public bool Assigned(uint epoch,string match)
        {
            if(epoch!=Epoch||State!=ConnectionState.Searching||!Limits.Id(match))return false;
            MatchId=match;State=ConnectionState.Match;return true;
        }
        public bool Accept(uint epoch,string match,ulong tick,RemotePose[] poses)
        {
            if(epoch!=Epoch||State!=ConnectionState.Match||match!=MatchId||tick<=LastTick||poses==null||
                poses.Length==0||poses.Length>Lobby.Players.Count)return false;
            frameIds.Clear();
            foreach(var pose in poses)if(!Lobby.Contains(pose.PlayerId)||!frameIds.Add(pose.PlayerId))return false;
            LastTick=tick;return true;
        }
        public void Close(DisconnectReason reason)
        {
            if(State==ConnectionState.Unavailable||State==ConnectionState.Closed)return;
            Epoch++;Identity=MatchId=null;Lobby=null;frameIds.Clear();LastTick=0;LastError=reason;
            State=reason==DisconnectReason.TransportLoss||reason==DisconnectReason.Timeout ? ConnectionState.Lost:ConnectionState.Closed;
        }
    }
}