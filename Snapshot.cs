using System;
using System.Collections.Generic;

namespace Punkim;

internal sealed class Snapshot
{
	public GamePhase Phase;

	public string Status = "Procurando Among Us...";

	public string Detail = "";

	public bool Partial;

	public DateTime Updated = DateTime.MinValue;

	public List<PlayerRow> Players = new List<PlayerRow>();

	public ulong Version;

	public int ReadMs;

	public int RpmCalls;

	public int ImpostorCount;

	public int AliveCount;

	public int ConnectedCount;
}
