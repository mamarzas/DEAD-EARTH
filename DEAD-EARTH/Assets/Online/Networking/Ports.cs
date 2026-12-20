using System;
using System.Threading;
using System.Threading.Tasks;

namespace DeadEarth.Online
{
    // Adapter contracts only. No concrete transport, host name, login, or token is configured.
    public interface ISessionTransport : IDisposable
    {
        event Action<DisconnectReason> Disconnected;
        Task<Member> ConnectAsync(int protocol,CancellationToken cancellation);
        Task LeaveAsync(CancellationToken cancellation);
    }
    public interface ILobbyDirectory
    {
        event Action<Roster> Changed;
        Task<Roster> JoinAsync(string lobbyId,CancellationToken cancellation);
        Task SetReadyAsync(bool ready,CancellationToken cancellation);
    }
    public interface IMatchmaker
    {
        Task<string> RequestAssignmentAsync(string sessionId,CancellationToken cancellation);
    }
    public interface ISynchronization
    {
        void Submit(Intent input);
        event Action<string,ulong,RemotePose[]> ServerFrame;
    }
}