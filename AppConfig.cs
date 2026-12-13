using System.Runtime.Serialization;

namespace Punkim;

[DataContract]
internal sealed class AppConfig
{
	[DataMember] public string WebhookUrl = "";

	[DataMember] public string WebhookName = "PUNKIM EXTERNAL";

	[DataMember] public bool AutoSend;

	[DataMember] public int AutoSendSeconds = 30;

	[DataMember] public bool SendOnPhaseChange = true;

	[DataMember] public bool IncludeEvents = true;

	[DataMember] public bool OnlyInGame = true;

	[DataMember] public bool IncludeDead = true;

	[DataMember] public bool ShowDead = true;

	[DataMember] public bool ShowDisconnected = true;

	[DataMember] public bool OnlyImpostors;

	[DataMember] public bool HideUnknown;

	[DataMember] public bool TopMost = true;

	[DataMember] public bool StreamerMode;

	[DataMember] public bool AlertsMeeting = true;

	[DataMember] public bool AlertsImpostorDeath = true;

	[DataMember] public int OpacityPercent = 100;

	[DataMember] public int SortMode;

	[DataMember] public int LastTab;

	[DataMember] public int WindowX;

	[DataMember] public int WindowY;

	[DataMember] public bool HasWindowPosition;
}
