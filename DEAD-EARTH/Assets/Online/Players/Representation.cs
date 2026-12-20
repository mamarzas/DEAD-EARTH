using System;

namespace DeadEarth.Online
{
    public sealed class Member
    {
        public string Id {get;}
        public string DisplayName {get;}
        public bool Ready {get;}
        public Member(string id,string label,bool ready)
        {
            if(!Limits.Id(id) || string.IsNullOrWhiteSpace(label) || label.Length>32 || Array.Exists(label.ToCharArray(),char.IsControl))
                throw new ArgumentException("Invalid lobby member.");
            Id=id;DisplayName=label;Ready=ready;
        }
    }

    // Only intent goes upstream. The server must calculate hits, movement and rewards itself.
    public readonly struct Intent
    {
        public readonly uint Sequence;
        public readonly float X,Z,Heading;
        public readonly bool Fire;
        public Intent(uint sequence,float x,float z,float heading,bool fire)
        {
            if(sequence==0||!Limits.Finite(x)||!Limits.Finite(z)||x*x+z*z>1.0001f ||
               !Limits.Finite(heading)||Math.Abs(heading)>Math.PI+.001)throw new ArgumentOutOfRangeException(nameof(sequence));
            Sequence=sequence;X=x;Z=z;Heading=heading;Fire=fire;
        }
    }

    public readonly struct RemotePose
    {
        public readonly string PlayerId;
        public readonly float X,Y,Z,Yaw;
        public readonly byte Health;
        public RemotePose(string id,float x,float y,float z,float yaw,byte health)
        {
            if(!Limits.Id(id)||!Limits.Finite(x)||!Limits.Finite(y)||!Limits.Finite(z)||!Limits.Finite(yaw)||health>100)
                throw new ArgumentException("Malformed remote pose.");
            PlayerId=id;X=x;Y=y;Z=z;Yaw=yaw;Health=health;
        }
    }
}