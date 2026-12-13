namespace Punkim;

internal sealed class PlayerRow
{
	public int Id;

	public string Name = "";

	public int ColorId = -1;

	public bool Dead;

	public bool Disconnected;

	public bool WasEjected;

	public Team Team;

	public string Role = "";

	public int RoleType;

	public string ColorName => GamePalette.NameOf(ColorId);

	public string TeamLabel => Team switch
	{
		Team.Impostor => "IMPOSTOR",
		Team.Crew => "TRIPULANTE",
		_ => "DESCONHECIDO"
	};

	public string StatusLabel
	{
		get
		{
			if (Disconnected)
			{
				return "Desconectado";
			}
			if (Dead)
			{
				return WasEjected ? "Ejetado" : "Morto";
			}
			return "Vivo";
		}
	}

	public string DisplayName(bool streamerMode)
	{
		return streamerMode ? MaskName(Name, Id) : Name;
	}

	public static string MaskName(string name, int id)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "Jogador " + id;
		}
		if (name.Length <= 2)
		{
			return name.Substring(0, 1) + "***";
		}
		return name.Substring(0, 2) + "***";
	}
}
