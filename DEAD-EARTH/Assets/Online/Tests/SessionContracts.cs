using System;
using NUnit.Framework;

namespace DeadEarth.Online.Tests
{
    public class SessionContracts
    {
        readonly Member me=new Member("p1","Operator",true);
        [Test] public void DisabledByDefault()
        {
            var session=new Session();Assert.IsFalse(session.Begin());
            Assert.AreEqual(ConnectionState.Unavailable,session.State);
        }
        [Test] public void RejectsMalformedData()
        {
            Assert.Throws<ArgumentException>(()=>new Roster("L1",1,new[]{me,me}));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new Intent(3,float.NaN,0,0,false));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new Intent(1,1,1,0,false));
            Assert.Throws<ArgumentException>(()=>new RemotePose("a",0,0,0,0,110));
        }
        [Test] public void RejectsStaleFramesWrongSessionsUnknownMembersAndLateCallbacks()
        {
            var s=new Session(true);var r=new Roster("L1",1,new[]{me});
            Assert.IsTrue(s.Begin());uint attempt=s.Epoch;
            Assert.IsFalse(s.Assigned(attempt,"server"));
            Assert.IsTrue(s.Joined(attempt,me,r)); Assert.IsFalse(s.Refresh(attempt,r));
            Assert.IsTrue(s.Searching(attempt));Assert.IsTrue(s.Assigned(attempt,"M1"));
            var poses=new[]{new RemotePose("p1",0,1,2,0,100)};
            Assert.IsTrue(s.Accept(attempt,"M1",31,poses));Assert.IsFalse(s.Accept(attempt,"M1",30,poses));
            Assert.IsFalse(s.Accept(attempt,"M2",32,poses));
            Assert.IsFalse(s.Accept(attempt,"M1",32,new[]{new RemotePose("p2",1,2,3,0,80)}));
            Assert.AreEqual(31,s.LastTick);
            s.Close(DisconnectReason.TransportLoss);Assert.IsNull(s.Lobby);Assert.IsNull(s.Identity);
            Assert.IsTrue(s.Begin());Assert.IsFalse(s.Joined(attempt,me,r));
            s.Close(DisconnectReason.UserExit);Assert.IsFalse(s.Begin());
        }
    }
}