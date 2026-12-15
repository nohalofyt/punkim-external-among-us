using System;
using System.Collections.Generic;

namespace Punkim
{
    internal enum GamePhase
    {
        Disconnected = 0,
        Unsupported = 1,
        Menu = 2,
        Lobby = 3,
        Loading = 4,
        Playing = 5,
        Meeting = 6,
        Ended = 7
    }

    internal enum Team
    {
        Unknown = 0,
        Crew = 1,
        Impostor = 2
    }

    internal sealed class PlayerRow
    {
        public int Id;
        public int ClientId;
        public string Name;
        public int ColorId;
        public bool Dead;
        public bool Disconnected;
        public bool WasEjected;
        public Team Team;
        public string Role;
        public int RoleType;

        public bool IsLocal;
        public bool HasPosition;
        public float X;
        public float Y;

        internal ulong Control;
        internal ulong Info;
        internal ulong Outfit;
    }

    internal sealed class Snapshot
    {
        public GamePhase Phase;
        public string Status;
        public string Detail;
        public bool Partial;
        public DateTime Updated;

        public readonly List<PlayerRow> Players = new List<PlayerRow>();

        public bool HasLocal;
        public float LocalX;
        public float LocalY;
        public bool EspReady;
        public string EspStatus;

        public Snapshot()
        {
            Status = "";
            Detail = "";
            EspStatus = "";
            Updated = DateTime.UtcNow;
        }
    }
}
