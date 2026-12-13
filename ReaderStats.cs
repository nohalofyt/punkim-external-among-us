using System;

namespace Punkim;

internal sealed class ReaderStats
{
	public int Pid;

	public ulong ModuleBase;

	public bool Supported;

	public string AttachStatus = "";

	public string Hash = "";

	public int ReadMs;

	public int RpmCalls;

	public long TotalReads;

	public int Players;

	public ReaderStats Clone()
	{
		return new ReaderStats
		{
			Pid = Pid,
			ModuleBase = ModuleBase,
			Supported = Supported,
			AttachStatus = AttachStatus,
			Hash = Hash,
			ReadMs = ReadMs,
			RpmCalls = RpmCalls,
			TotalReads = TotalReads,
			Players = Players
		};
	}
}
