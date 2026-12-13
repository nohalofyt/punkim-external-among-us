using System;

namespace Punkim;

internal enum TrackKind
{
	Info,
	Join,
	Leave,
	Death,
	Eject,
	Disconnect,
	Meeting,
	Role,
	Phase,
	Impostor
}

internal sealed class TrackEvent
{
	public DateTime Time;

	public TrackKind Kind;

	public string Text = "";

	public string Subject = "";

	public int SubjectId;

	public TrackEvent(DateTime time, TrackKind kind, string text, string subject = "", int subjectId = 0)
	{
		Time = time;
		Kind = kind;
		Text = text;
		Subject = subject ?? "";
		SubjectId = subjectId;
	}
}
