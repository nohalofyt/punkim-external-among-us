namespace Punkim;

internal enum GamePhase
{
	Disconnected,
	Unsupported,
	Menu,
	Lobby,
	Loading,
	Playing,
	Meeting,
	Ended
}

internal enum Team
{
	Unknown,
	Crew,
	Impostor
}

internal enum SortMode
{
	Team,
	Name,
	Color,
	Status
}

internal enum PageTab
{
	Players,
	Events,
	Webhook,
	Settings
}
