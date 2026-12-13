using System;
using System.Collections.Generic;

namespace Punkim;

internal sealed class SessionTracker
{
	private readonly Dictionary<int, PlayerRow> _known = new Dictionary<int, PlayerRow>();

	private GamePhase _phase;

	private bool _seeded;

	public void Reset()
	{
		_known.Clear();
		_seeded = false;
		_phase = GamePhase.Disconnected;
	}

	public List<TrackEvent> Observe(Snapshot snapshot, DateTime now)
	{
		List<TrackEvent> events = new List<TrackEvent>();
		if (snapshot == null)
		{
			return events;
		}
		if (snapshot.Phase == GamePhase.Disconnected || snapshot.Phase == GamePhase.Unsupported)
		{
			Reset();
			return events;
		}
		if (snapshot.Phase == GamePhase.Menu)
		{
			if (_seeded)
			{
				events.Add(new TrackEvent(now, TrackKind.Phase, "Voltou ao menu principal."));
				Reset();
			}
			return events;
		}
		if (snapshot.Phase == GamePhase.Loading)
		{
			return events;
		}
		if (!_seeded)
		{
			Seed(snapshot);
			_seeded = true;
			_phase = snapshot.Phase;
			if (snapshot.Phase == GamePhase.Lobby)
			{
				events.Add(new TrackEvent(now, TrackKind.Info, "Sala de espera carregada."));
			}
			else if (snapshot.Phase == GamePhase.Playing || snapshot.Phase == GamePhase.Meeting)
			{
				events.Add(new TrackEvent(now, TrackKind.Info, "Partida detectada."));
			}
			return events;
		}

		if (snapshot.Phase != _phase)
		{
			GamePhase old = _phase;
			_phase = snapshot.Phase;
			switch (snapshot.Phase)
			{
			case GamePhase.Lobby:
				if (old == GamePhase.Ended || old == GamePhase.Menu)
				{
					_known.Clear();
					Seed(snapshot);
					events.Add(new TrackEvent(now, TrackKind.Phase, "Nova sala de espera."));
				}
				else
				{
					events.Add(new TrackEvent(now, TrackKind.Phase, "Voltou para a sala de espera."));
				}
				break;
			case GamePhase.Playing:
				if (old == GamePhase.Meeting)
				{
					events.Add(new TrackEvent(now, TrackKind.Meeting, "Reunião encerrada."));
				}
				else
				{
					events.Add(new TrackEvent(now, TrackKind.Phase, "A partida começou."));
				}
				break;
			case GamePhase.Meeting:
				events.Add(new TrackEvent(now, TrackKind.Meeting, "Reunião convocada."));
				break;
			case GamePhase.Ended:
				events.Add(new TrackEvent(now, TrackKind.Phase, "Fim de partida."));
				break;
			}
		}

		Dictionary<int, PlayerRow> current = new Dictionary<int, PlayerRow>();
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			PlayerRow player = snapshot.Players[i];
			if (!current.ContainsKey(player.Id))
			{
				current[player.Id] = player;
			}
		}

		foreach (KeyValuePair<int, PlayerRow> pair in current)
		{
			if (!_known.TryGetValue(pair.Key, out PlayerRow oldRow))
			{
				PlayerRow joined = pair.Value;
				events.Add(PlayerEvent(now, TrackKind.Join, joined, joined.Name + " entrou na sala (#" + joined.Id + ")."));
				continue;
			}
			PlayerRow row = pair.Value;
			if (!oldRow.Dead && row.Dead)
			{
				if (row.WasEjected)
				{
					events.Add(PlayerEvent(now, TrackKind.Eject, row, row.Name + " foi ejetado."));
				}
				else
				{
					events.Add(PlayerEvent(now, TrackKind.Death, row, row.Name + " morreu."));
				}
			}
			if (!oldRow.Disconnected && row.Disconnected)
			{
				events.Add(PlayerEvent(now, TrackKind.Disconnect, row, row.Name + " desconectou."));
			}
			if (oldRow.RoleType != row.RoleType)
			{
				events.Add(PlayerEvent(now, TrackKind.Role, row, row.Name + " revelou a função: " + row.Role + "."));
			}
			else if (oldRow.Team != Team.Impostor && row.Team == Team.Impostor)
			{
				events.Add(PlayerEvent(now, TrackKind.Impostor, row, row.Name + " foi revelado impostor."));
			}
		}

		if (!snapshot.Partial)
		{
			List<int> left = new List<int>();
			foreach (KeyValuePair<int, PlayerRow> pair in _known)
			{
				if (!current.ContainsKey(pair.Key))
				{
					left.Add(pair.Key);
				}
			}
			for (int i = 0; i < left.Count; i++)
			{
				PlayerRow row = _known[left[i]];
				events.Add(PlayerEvent(now, TrackKind.Leave, row, row.Name + " saiu da sala."));
			}
		}

		_known.Clear();
		foreach (KeyValuePair<int, PlayerRow> pair in current)
		{
			_known[pair.Key] = pair.Value;
		}
		return events;
	}

	private static TrackEvent PlayerEvent(DateTime now, TrackKind kind, PlayerRow player, string text)
	{
		return new TrackEvent(now, kind, text, player.Name, player.Id);
	}

	private void Seed(Snapshot snapshot)
	{
		_known.Clear();
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			PlayerRow player = snapshot.Players[i];
			if (!_known.ContainsKey(player.Id))
			{
				_known[player.Id] = player;
			}
		}
	}
}
