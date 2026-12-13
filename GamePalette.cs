using System.Drawing;

namespace Punkim;

internal static class GamePalette
{
	public static readonly Color[] Colors = new Color[18]
	{
		Color.FromArgb(197, 17, 17),
		Color.FromArgb(19, 46, 209),
		Color.FromArgb(17, 127, 45),
		Color.FromArgb(237, 84, 186),
		Color.FromArgb(239, 125, 13),
		Color.FromArgb(245, 245, 87),
		Color.FromArgb(63, 71, 78),
		Color.FromArgb(214, 224, 240),
		Color.FromArgb(107, 47, 187),
		Color.FromArgb(113, 73, 30),
		Color.FromArgb(56, 221, 219),
		Color.FromArgb(80, 240, 57),
		Color.FromArgb(96, 37, 42),
		Color.FromArgb(255, 141, 210),
		Color.FromArgb(255, 255, 115),
		Color.FromArgb(119, 135, 145),
		Color.FromArgb(159, 116, 80),
		Color.FromArgb(236, 89, 89)
	};

	public static readonly string[] Names = new string[18]
	{
		"Vermelho", "Azul", "Verde", "Rosa", "Laranja", "Amarelo", "Preto", "Branco", "Roxo", "Marrom",
		"Ciano", "Lima", "Vinho", "Rosé", "Banana", "Cinza", "Caqui", "Coral"
	};

	public static readonly string[] Emoji = new string[18]
	{
		"🔴", "🔵", "🟢", "🌸", "🟠", "🟡", "⚫", "⚪", "🟣", "🟤",
		"💠", "🍋", "🍷", "🌷", "🍌", "🩶", "🟤", "🟥"
	};

	public static Color ColorOf(int id)
	{
		if (id >= 0 && id < Colors.Length)
		{
			return Colors[id];
		}
		return Color.FromArgb(120, 126, 138);
	}

	public static string NameOf(int id)
	{
		if (id >= 0 && id < Names.Length)
		{
			return Names[id];
		}
		if (id < 0)
		{
			return "Cor desconhecida";
		}
		return "Cor " + id;
	}

	public static string EmojiOf(int id)
	{
		if (id >= 0 && id < Emoji.Length)
		{
			return Emoji[id];
		}
		return "▫️";
	}
}
