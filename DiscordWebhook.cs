using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Punkim;

internal sealed class WebhookResult
{
	public bool Ok;

	public int Status;

	public string Message = "";
}

internal static class DiscordWebhook
{
	private const int EmbedColor = 15419476;

	static DiscordWebhook()
	{
		try
		{
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
		}
		catch
		{
		}
	}

	public static bool TryValidateUrl(string url, out string error)
	{
		error = "";
		if (string.IsNullOrWhiteSpace(url))
		{
			error = "Informe a URL do webhook.";
			return false;
		}
		url = url.Trim();
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
		{
			error = "URL inválida.";
			return false;
		}
		if (uri.Scheme != Uri.UriSchemeHttps)
		{
			error = "A URL precisa começar com https://";
			return false;
		}
		string host = uri.Host.ToLowerInvariant();
		if (host != "discord.com" && host != "discordapp.com" && host != "ptb.discord.com" && host != "canary.discord.com")
		{
			error = "Use uma URL de webhook do Discord.";
			return false;
		}
		if (!uri.AbsolutePath.StartsWith("/api/webhooks/", StringComparison.OrdinalIgnoreCase) || uri.AbsolutePath.Length < 20)
		{
			error = "O caminho não parece um webhook do Discord.";
			return false;
		}
		return true;
	}

	public static string BuildPayload(Snapshot snapshot, AppConfig config, IList<TrackEvent> events, bool test)
	{
		snapshot ??= new Snapshot();
		config ??= new AppConfig();
		StringBuilder json = new StringBuilder(4096);
		string username = string.IsNullOrWhiteSpace(config.WebhookName) ? "PUNKIM EXTERNAL" : config.WebhookName.Trim();
		if (username.Length > 80)
		{
			username = username.Substring(0, 80);
		}

		json.Append("{\"username\":\"").Append(JsonUtil.Escape(username)).Append("\",");
		json.Append("\"allowed_mentions\":{\"parse\":[]},");
		json.Append("\"embeds\":[{");
		json.Append("\"color\":").Append(EmbedColor).Append(',');
		json.Append("\"timestamp\":\"").Append(JsonUtil.Iso(DateTime.UtcNow)).Append("\",");

		if (test)
		{
			json.Append("\"title\":\"✅ Webhook conectado\",");
			json.Append("\"description\":\"");
			json.Append("Teste do painel **punkim external among us**.\\n");
			json.Append("Build ").Append(GameOffsets.BuildLabel).Append("\\n");
			json.Append("Leitura externa funcionando. Agora você pode enviar a lista da partida.\\n\\n");
			json.Append("Jogadores no snapshot atual: ").Append(snapshot.Players.Count);
			json.Append("\"");
			json.Append(",\"footer\":{\"text\":\"").Append(JsonUtil.Escape("punkim external • build " + GameOffsets.BuildId)).Append("\"}");
			json.Append("}]}");
			return json.ToString();
		}

		string phase = PhaseTitle(snapshot.Phase);
		string title = phase + " • " + Count(snapshot.Players.Count, "jogador", "jogadores");
		json.Append("\"title\":\"").Append(JsonUtil.Escape(title)).Append("\",");

		StringBuilder description = new StringBuilder(512);
		description.Append("**").Append(snapshot.ImpostorCount).Append(snapshot.ImpostorCount == 1 ? " impostor**" : " impostores**");
		description.Append(" • ").Append(snapshot.AliveCount).Append(" vivos");
		description.Append(" • ").Append(snapshot.Players.Count).Append(" na lista");
		if (snapshot.Phase == GamePhase.Meeting)
		{
			description.Append(" • **reunião em andamento**");
		}
		else if (snapshot.Phase == GamePhase.Playing)
		{
			description.Append(" • partida em andamento");
		}
		if (!string.IsNullOrWhiteSpace(snapshot.Detail))
		{
			description.Append("\n").Append(JsonEscapeMarkdown(snapshot.Detail.Trim()));
		}

		if (config.IncludeEvents && events != null && events.Count > 0)
		{
			description.Append("\n\n**ÚLTIMOS EVENTOS**");
			int limit = Math.Min(6, events.Count);
			for (int i = 0; i < limit; i++)
			{
				TrackEvent item = events[i];
				description.Append("\n`").Append(item.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture)).Append("` ");
				description.Append(JsonEscapeMarkdown(Trim(item.Text, 120)));
			}
		}

		List<PlayerRow> players = new List<PlayerRow>();
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			PlayerRow player = snapshot.Players[i];
			if (!config.IncludeDead && (player.Dead || player.Disconnected))
			{
				continue;
			}
			players.Add(player);
		}

		if (players.Count > 20)
		{
			description.Append("\n\n**LISTA DE JOGADORES**");
			for (int i = 0; i < players.Count; i++)
			{
				PlayerRow player = players[i];
				string display = config.StreamerMode ? player.DisplayName(true) : player.Name;
				description.Append("\n").Append(GamePalette.EmojiOf(player.ColorId)).Append(' ').Append(JsonEscapeMarkdown(display));
				description.Append(" — ").Append(player.TeamLabel).Append(" • ").Append(player.StatusLabel).Append(" • ").Append(JsonEscapeMarkdown(player.Role));
			}
		}

		json.Append("\"description\":\"").Append(JsonUtil.Escape(Trim(description.ToString(), 3800))).Append("\",");

		if (players.Count <= 20)
		{
			json.Append("\"fields\":[");
			for (int i = 0; i < players.Count; i++)
			{
				PlayerRow player = players[i];
				if (i > 0)
				{
					json.Append(',');
				}
				string display = config.StreamerMode ? player.DisplayName(true) : player.Name;
				string fieldName = GamePalette.EmojiOf(player.ColorId) + " " + display;
				StringBuilder value = new StringBuilder();
				value.Append("**").Append(player.TeamLabel).Append("** • ").Append(player.StatusLabel);
				value.Append("\n#").Append(player.Id).Append(" • ").Append(player.ColorName).Append(" • ").Append(player.Role);
				json.Append("{\"name\":\"").Append(JsonUtil.Escape(Trim(fieldName, 250))).Append("\",");
				json.Append("\"value\":\"").Append(JsonUtil.Escape(Trim(value.ToString(), 1000))).Append("\",");
				json.Append("\"inline\":true}");
			}
			json.Append("],");
		}
		else
		{
			json.Append("\"fields\":[],");
		}

		json.Append("\"footer\":{\"text\":\"");
		string footer = "punkim external • build " + GameOffsets.BuildId + " • " + Count(snapshot.Players.Count, "jogador", "jogadores");
		json.Append(JsonUtil.Escape(footer));
		json.Append("\"}");
		json.Append("}]}");
		return json.ToString();
	}

	private static string PhaseTitle(GamePhase phase)
	{
		return phase switch
		{
			GamePhase.Disconnected => "Desconectado",
			GamePhase.Unsupported => "Versão não reconhecida",
			GamePhase.Menu => "Menu",
			GamePhase.Lobby => "Sala de espera",
			GamePhase.Loading => "Carregando",
			GamePhase.Playing => "Em partida",
			GamePhase.Meeting => "Reunião",
			GamePhase.Ended => "Partida encerrada",
			_ => "Status"
		};
	}

	private static string Count(int value, string singular, string plural)
	{
		return value + " " + (value == 1 ? singular : plural);
	}

	private static string Trim(string text, int max)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (text.Length <= max)
		{
			return text;
		}
		return text.Substring(0, Math.Max(0, max - 1)) + "…";
	}

	private static string JsonEscapeMarkdown(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		return text.Replace("\\", "\\\\").Replace("*", "\\*").Replace("_", "\\_").Replace("~", "\\~").Replace("`", "\\`");
	}

	public static Task<WebhookResult> SendAsync(string url, string payload)
	{
		return Task.Run(() => Send(url, payload));
	}

	private static WebhookResult Send(string url, string payload)
	{
		WebhookResult result = new WebhookResult();
		if (!TryValidateUrl(url, out string error))
		{
			result.Message = error;
			return result;
		}
		try
		{
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url.Trim());
			request.Method = "POST";
			request.ContentType = "application/json";
			request.UserAgent = "PunkimExternal/2.0";
			request.Accept = "application/json";
			request.Timeout = 10000;
			request.ReadWriteTimeout = 10000;
			request.KeepAlive = false;
			ServicePointManager.Expect100Continue = false;
			byte[] data = Encoding.UTF8.GetBytes(payload);
			using (Stream stream = request.GetRequestStream())
			{
				stream.Write(data, 0, data.Length);
			}
			using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
			{
				result.Status = (int)response.StatusCode;
				result.Ok = result.Status >= 200 && result.Status < 300;
				using StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
				string body = reader.ReadToEnd();
				result.Message = result.Ok ? "Enviado com sucesso." : Trim(body, 300);
			}
		}
		catch (WebException ex)
		{
			if (ex.Response is HttpWebResponse response)
			{
				result.Status = (int)response.StatusCode;
				try
				{
					using StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
					string body = reader.ReadToEnd();
					result.Message = StatusMessage(result.Status, body);
				}
				catch
				{
					result.Message = StatusMessage(result.Status, ex.Message);
				}
				response.Dispose();
			}
			else
			{
				result.Message = ex.Status == WebExceptionStatus.Timeout
					? "Tempo esgotado ao falar com o Discord."
					: ex.Message;
			}
		}
		catch (Exception ex)
		{
			result.Message = ex.Message;
		}
		return result;
	}

	private static string StatusMessage(int status, string body)
	{
		string detail = Trim((body ?? "").Replace("\r", " ").Replace("\n", " "), 220);
		if (status == 401 || status == 403)
		{
			return "Webhook inválido ou removido (HTTP " + status + ").";
		}
		if (status == 404)
		{
			return "Webhook não encontrado (HTTP 404). Confira a URL.";
		}
		if (status == 429)
		{
			return "Limite de envios do Discord atingido (HTTP 429). Aguarde um pouco.";
		}
		return "Falha HTTP " + status + (string.IsNullOrEmpty(detail) ? "." : ": " + detail);
	}
}
