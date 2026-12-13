using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Punkim;

public sealed class MainForm : Form
{
	private static class UiNative
	{
		[DllImport("user32.dll")]
		public static extern bool ReleaseCapture();

		[DllImport("user32.dll")]
		public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	}

	private readonly GameReader _reader;

	private readonly AppConfig _config;

	private readonly Timer _uiTimer;

	private readonly Timer _hotkeyTimer;

	private readonly Timer _backgroundTimer;

	private readonly Timer _autoTimer;

	private readonly StatusCard _statusCard;

	private readonly TabStrip _tabs;

	private readonly SearchBox _search;

	private readonly PillButton _sortButton;

	private readonly ToggleChip _onlyImpostors;

	private readonly ToggleChip _showDead;

	private readonly ToggleChip _showDisconnected;

	private readonly ToggleChip _hideUnknown;

	private readonly PlayerList _players;

	private readonly EventLogView _events;

	private readonly TextBlock _eventsInfo;

	private readonly PillButton _eventsCopy;

	private readonly PillButton _eventsClear;

	private readonly SecretField _webhookField;

	private readonly PillButton _webhookTest;

	private readonly PillButton _webhookSend;

	private readonly PillButton _webhookSave;

	private readonly ToggleChip _autoSend;

	private readonly NumberStepper _interval;

	private readonly ToggleChip _sendOnPhase;

	private readonly ToggleChip _includeEvents;

	private readonly ToggleChip _onlyInGame;

	private readonly ToggleChip _includeDead;

	private readonly TextBlock _webhookStatus;

	private readonly NoteCard _webhookInfo;

	private readonly NoteCard _webhookSafety;

	private readonly ToggleChip _topMost;

	private readonly ToggleChip _streamer;

	private readonly ToggleChip _alertsMeeting;

	private readonly ToggleChip _alertsImpostorDeath;

	private readonly NumberStepper _opacity;

	private readonly PillButton _reconnect;

	private readonly PillButton _exportCsv;

	private readonly PillButton _copyRoster;

	private readonly PillButton _openConfig;

	private readonly PillButton _copyDiag;

	private readonly TextBlock _diagnostics;

	private readonly NoteCard _limitCard;

	private readonly NoteCard _shortcutCard;

	private readonly TextBlock _footerHint;

	private readonly PillButton _hideButton;

	private readonly PillButton _exitButton;

	private readonly IconButton _minButton;

	private readonly IconButton _closeButton;

	private readonly NotifyIcon _tray;

	private readonly ContextMenuStrip _trayMenu;

	private readonly ToolTip _toolTip;

	private readonly Image _sourceImage;

	private readonly Font _titleFont;

	private readonly Font _brandFont;

	private readonly Font _buildFont;

	private readonly Font _versionFont;

	private readonly SessionTracker _tracker;

	private readonly List<TrackEvent> _eventLog = new List<TrackEvent>();

	private readonly Control[] _playerPage;

	private readonly Control[] _eventsPage;

	private readonly Control[] _webhookPage;

	private readonly Control[] _settingsPage;

	private Bitmap _background;

	private Snapshot _lastSnapshot;

	private ulong _lastVersion = ulong.MaxValue;

	private SortMode _sortMode = SortMode.Team;

	private PageTab _page = PageTab.Players;

	private bool _filtersDirty = true;

	private bool _insertDown;

	private bool _f8Down;

	private bool _f9Down;

	private bool _trayHintShown;

	private bool _exitRequested;

	private bool _initializing = true;

	private bool _webhookBusy;

	private int _unreadEvents;

	private int _statsTick;

	private DateTime _lastWebhookAttempt = DateTime.MinValue;

	private DateTime _lastWebhookSent = DateTime.MinValue;

	public MainForm()
	{
		_config = ConfigStore.Load();
		Text = "punkim external among us";
		ClientSize = new Size(520, 820);
		MinimumSize = new Size(500, 700);
		MaximumSize = Size.Empty;
		StartPosition = FormStartPosition.CenterScreen;
		FormBorderStyle = FormBorderStyle.None;
		BackColor = Theme.Background;
		ForeColor = Theme.Text;
		AutoScaleMode = AutoScaleMode.None;
		DoubleBuffered = true;
		TopMost = true;
		MaximizeBox = false;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

		_titleFont = new Font("Segoe UI", 23f, FontStyle.Bold);
		_brandFont = new Font("Segoe UI", 6.75f, FontStyle.Bold);
		_buildFont = new Font("Segoe UI", 6.5f, FontStyle.Bold);
		_versionFont = new Font("Segoe UI", 6.75f, FontStyle.Regular);

		_sourceImage = LoadSplash();
		_background = ComposeBackground(_sourceImage, ClientSize);
		BackgroundImage = _background;
		BackgroundImageLayout = ImageLayout.None;

		_backgroundTimer = new Timer { Interval = 160 };
		_backgroundTimer.Tick += delegate
		{
			_backgroundTimer.Stop();
			RefreshBackground();
		};

		_statusCard = new StatusCard();
		_tabs = new TabStrip("Jogadores", "Eventos", "Webhook", "Ajustes");
		_search = new SearchBox();
		_sortButton = new PillButton("ORDEM: EQUIPE");
		_onlyImpostors = new ToggleChip { Text = "Só impostores", AccentColor = Theme.Accent };
		_showDead = new ToggleChip { Text = "Mostrar mortos", AccentColor = Theme.Teal };
		_showDisconnected = new ToggleChip { Text = "Mostrar desconectados", AccentColor = Theme.Amber };
		_hideUnknown = new ToggleChip { Text = "Ocultar desconhecidos", AccentColor = Theme.Purple };
		_players = new PlayerList();
		_events = new EventLogView();
		_eventsInfo = new TextBlock("0 EVENTOS", new Font("Segoe UI", 7.5f, FontStyle.Bold), Theme.TextFaint)
		{
			Align = ContentAlignment.MiddleLeft
		};
		_eventsCopy = new PillButton("Copiar");
		_eventsClear = new PillButton("Limpar");
		_webhookField = new SecretField();
		_webhookTest = new PillButton("Testar");
		_webhookSend = new PillButton("Enviar agora") { Primary = true };
		_webhookSave = new PillButton("Salvar");
		_autoSend = new ToggleChip { Text = "Envio automático", AccentColor = Theme.Blue };
		_interval = new NumberStepper { Label = "A cada", Suffix = " s", Minimum = 10, Maximum = 300, Step = 5, Value = 30 };
		_sendOnPhase = new ToggleChip { Text = "Enviar ao mudar de fase", AccentColor = Theme.Teal };
		_includeEvents = new ToggleChip { Text = "Incluir eventos", AccentColor = Theme.Purple };
		_onlyInGame = new ToggleChip { Text = "Só em partida", AccentColor = Theme.Blue };
		_includeDead = new ToggleChip { Text = "Incluir mortos", AccentColor = Theme.Teal };
		_webhookStatus = new TextBlock("Nenhum webhook configurado.", new Font("Segoe UI", 8f), Theme.TextFaint)
		{
			Align = ContentAlignment.TopLeft
		};
		_webhookInfo = new NoteCard("O QUE É ENVIADO", "Fase, jogadores, função, cor e status, além dos últimos eventos. Nada é enviado antes de você clicar em Enviar agora ou ativar o envio automático.", Theme.Blue);
		_webhookSafety = new NoteCard("URL E LIMITES", "A URL fica salva apenas neste PC, em %APPDATA%\\PunkimExternal\\config.json. O Discord limita webhooks a cerca de 30 mensagens por minuto.", Theme.Teal);
		_topMost = new ToggleChip { Text = "Sempre no topo", AccentColor = Theme.Blue };
		_streamer = new ToggleChip { Text = "Modo streamer", AccentColor = Theme.Purple };
		_alertsMeeting = new ToggleChip { Text = "Alertar reunião", AccentColor = Theme.Accent };
		_alertsImpostorDeath = new ToggleChip { Text = "Alertar impostor morto", AccentColor = Theme.Accent };
		_opacity = new NumberStepper { Label = "Opacidade", Suffix = "%", Minimum = 60, Maximum = 100, Step = 5, Value = 100 };
		_reconnect = new PillButton("Reconectar");
		_exportCsv = new PillButton("Exportar CSV");
		_copyRoster = new PillButton("Copiar lista");
		_openConfig = new PillButton("Abrir config");
		_copyDiag = new PillButton("Copiar diagnóstico");
		_diagnostics = new TextBlock("", new Font("Consolas", 7.25f), Theme.TextDim)
		{
			Align = ContentAlignment.TopLeft
		};
		_limitCard = new NoteCard("SOMENTE LEITURA", "Este painel lê a memória do Among Us. Nível, inventário e banimentos ficam no servidor e não podem ser alterados por um cliente externo de leitura.", Theme.Amber);
		_shortcutCard = new NoteCard("ATALHOS", "Insert mostra ou esconde o painel. F8 envia o webhook. F9 alterna sempre no topo. O painel continua ativo na bandeja.", Theme.Purple);
		_footerHint = new TextBlock("INS ocultar   •   F8 webhook   •   F9 topo", new Font("Segoe UI", 7f), Theme.TextFaint)
		{
			Align = ContentAlignment.MiddleLeft
		};
		_hideButton = new PillButton("Minimizar");
		_exitButton = new PillButton("Sair");
		_minButton = new IconButton("–");
		_closeButton = new IconButton("×");

		_playerPage = new Control[] { _search, _sortButton, _onlyImpostors, _showDead, _showDisconnected, _hideUnknown, _players };
		_eventsPage = new Control[] { _eventsInfo, _eventsCopy, _eventsClear, _events };
		_webhookPage = new Control[] { _webhookField, _webhookTest, _webhookSend, _webhookSave, _autoSend, _interval, _sendOnPhase, _includeEvents, _onlyInGame, _includeDead, _webhookStatus, _webhookInfo, _webhookSafety };
		_settingsPage = new Control[] { _topMost, _streamer, _alertsMeeting, _alertsImpostorDeath, _opacity, _reconnect, _exportCsv, _copyRoster, _openConfig, _copyDiag, _diagnostics, _limitCard, _shortcutCard };

		Controls.Add(_statusCard);
		Controls.Add(_tabs);
		AddRange(Controls, _playerPage);
		AddRange(Controls, _eventsPage);
		AddRange(Controls, _webhookPage);
		AddRange(Controls, _settingsPage);
		Controls.Add(_footerHint);
		Controls.Add(_hideButton);
		Controls.Add(_exitButton);
		Controls.Add(_minButton);
		Controls.Add(_closeButton);

		_toolTip = new ToolTip();
		_toolTip.SetToolTip(_minButton, "Minimizar");
		_toolTip.SetToolTip(_closeButton, "Ocultar painel (Insert para voltar)");
		_toolTip.SetToolTip(_hideButton, "Minimizar para a barra de tarefas");
		_toolTip.SetToolTip(_exitButton, "Fechar o painel");
		_toolTip.SetToolTip(_search, "Buscar por nome, ID, cor ou função");
		_toolTip.SetToolTip(_sortButton, "Alterar a ordenação da lista");

		_trayMenu = DarkMenu.Create();
		ToolStripMenuItem openItem = new ToolStripMenuItem("Abrir painel");
		openItem.Click += delegate { ShowPanel(); };
		ToolStripMenuItem sendItem = new ToolStripMenuItem("Enviar webhook agora");
		sendItem.Click += delegate { _ = SendWebhookAsync(false); };
		ToolStripMenuItem exitItem = new ToolStripMenuItem("Sair");
		exitItem.Click += delegate { RequestExit(); };
		_trayMenu.Items.Add(openItem);
		_trayMenu.Items.Add(sendItem);
		_trayMenu.Items.Add(new ToolStripSeparator());
		_trayMenu.Items.Add(exitItem);

		_tray = new NotifyIcon
		{
			Icon = LoadAppIcon(),
			Text = "punkim external among us",
			Visible = true,
			ContextMenuStrip = _trayMenu
		};
		_tray.DoubleClick += delegate { ShowPanel(); };

		_tracker = new SessionTracker();
		_reader = new GameReader();

		ApplyConfig();
		SetPage(_page, false);
		WireEvents();
		LayoutControls();
		_initializing = false;

		_reader.Start();
		_uiTimer = new Timer { Interval = 100 };
		_uiTimer.Tick += delegate { UpdateUi(); };
		_uiTimer.Start();
		_hotkeyTimer = new Timer { Interval = 50 };
		_hotkeyTimer.Tick += delegate { PollHotkeys(); };
		_hotkeyTimer.Start();
		_autoTimer = new Timer { Interval = 1000 };
		_autoTimer.Tick += delegate { AutoWebhookTick(); };
		_autoTimer.Start();

		ResizeEnd += delegate
		{
			_backgroundTimer.Stop();
			RefreshBackground();
			SaveConfig();
		};
		FormClosing += HandleFormClosing;
	}

	private static void AddRange(Control.ControlCollection controls, Control[] items)
	{
		for (int i = 0; i < items.Length; i++)
		{
			controls.Add(items[i]);
		}
	}

	private void ApplyConfig()
	{
		_onlyImpostors.Checked = _config.OnlyImpostors;
		_showDead.Checked = _config.ShowDead;
		_showDisconnected.Checked = _config.ShowDisconnected;
		_hideUnknown.Checked = _config.HideUnknown;
		_topMost.Checked = _config.TopMost;
		TopMost = _config.TopMost;
		_streamer.Checked = _config.StreamerMode;
		_alertsMeeting.Checked = _config.AlertsMeeting;
		_alertsImpostorDeath.Checked = _config.AlertsImpostorDeath;
		_autoSend.Checked = _config.AutoSend;
		_sendOnPhase.Checked = _config.SendOnPhaseChange;
		_includeEvents.Checked = _config.IncludeEvents;
		_onlyInGame.Checked = _config.OnlyInGame;
		_includeDead.Checked = _config.IncludeDead;
		_interval.Value = Math.Max(10, Math.Min(300, _config.AutoSendSeconds));
		_opacity.Value = Math.Max(60, Math.Min(100, _config.OpacityPercent));
		Opacity = _opacity.Value / 100.0;
		_webhookField.Url = _config.WebhookUrl ?? "";
		_sortMode = (SortMode)Math.Max(0, Math.Min(3, _config.SortMode));
		_page = (PageTab)Math.Max(0, Math.Min(3, _config.LastTab));
		_tabs.SetActive((int)_page, false);
		UpdateSortText();
		UpdateWebhookStatus(_config.WebhookUrl, "", Theme.TextFaint);
		if (_config.HasWindowPosition)
		{
			Rectangle bounds = new Rectangle(_config.WindowX, _config.WindowY, Width, Height);
			Screen target = null;
			Screen[] screens = Screen.AllScreens;
			for (int i = 0; i < screens.Length; i++)
			{
				if (screens[i].WorkingArea.IntersectsWith(bounds))
				{
					target = screens[i];
					break;
				}
			}
			if (target != null)
			{
				Rectangle work = target.WorkingArea;
				int maxX = Math.Max(work.Left, work.Right - Math.Min(Width, work.Width));
				int maxY = Math.Max(work.Top, work.Bottom - Math.Min(Height, work.Height));
				StartPosition = FormStartPosition.Manual;
				Location = new Point(
					Math.Min(Math.Max(_config.WindowX, work.Left), maxX),
					Math.Min(Math.Max(_config.WindowY, work.Top), maxY));
			}
		}
	}

	private void WireEvents()
	{
		_tabs.ActiveChanged += delegate
		{
			SetPage((PageTab)_tabs.ActiveIndex, true);
		};
		_onlyImpostors.CheckedChanged += delegate
		{
			_config.OnlyImpostors = _onlyImpostors.Checked;
			_filtersDirty = true;
			SaveConfig();
		};
		_showDead.CheckedChanged += delegate
		{
			_config.ShowDead = _showDead.Checked;
			_filtersDirty = true;
			SaveConfig();
		};
		_showDisconnected.CheckedChanged += delegate
		{
			_config.ShowDisconnected = _showDisconnected.Checked;
			_filtersDirty = true;
			SaveConfig();
		};
		_hideUnknown.CheckedChanged += delegate
		{
			_config.HideUnknown = _hideUnknown.Checked;
			_filtersDirty = true;
			SaveConfig();
		};
		_topMost.CheckedChanged += delegate
		{
			TopMost = _topMost.Checked;
			_config.TopMost = _topMost.Checked;
			SaveConfig();
		};
		_streamer.CheckedChanged += delegate
		{
			_config.StreamerMode = _streamer.Checked;
			_filtersDirty = true;
			RefreshEventView();
			SaveConfig();
		};
		_alertsMeeting.CheckedChanged += delegate
		{
			_config.AlertsMeeting = _alertsMeeting.Checked;
			SaveConfig();
		};
		_alertsImpostorDeath.CheckedChanged += delegate
		{
			_config.AlertsImpostorDeath = _alertsImpostorDeath.Checked;
			SaveConfig();
		};
		_search.SearchChanged += delegate
		{
			_filtersDirty = true;
		};
		_sortButton.Click += delegate
		{
			_sortMode = (SortMode)(((int)_sortMode + 1) % 4);
			_config.SortMode = (int)_sortMode;
			UpdateSortText();
			RebuildPlayerView();
			SaveConfig();
		};
		_players.FilterRequested += delegate(object sender, PlayerFilterEventArgs e)
		{
			_search.SetQuery(e.Player.Name);
			_filtersDirty = true;
			RebuildPlayerView();
		};
		_eventsCopy.Click += delegate { CopyEvents(); };
		_eventsClear.Click += delegate { ClearEvents(); };
		_webhookField.UrlChanged += delegate
		{
			_config.WebhookUrl = _webhookField.Url;
			if (!string.IsNullOrWhiteSpace(_config.WebhookUrl))
			{
				UpdateWebhookStatus(_config.WebhookUrl, "URL alterada. Use Testar para validar.", Theme.TextDim);
			}
			SaveConfig();
		};
		_webhookTest.Click += delegate { _ = SendWebhookAsync(true); };
		_webhookSend.Click += delegate { _ = SendWebhookAsync(false); };
		_webhookSave.Click += delegate
		{
			_config.WebhookUrl = _webhookField.Url;
			if (!DiscordWebhook.TryValidateUrl(_config.WebhookUrl, out string error))
			{
				UpdateWebhookStatus(_config.WebhookUrl, error, Theme.Danger);
				return;
			}
			SaveConfig();
			UpdateWebhookStatus(_config.WebhookUrl, "Webhook salvo. Use Testar para confirmar.", Theme.Teal);
		};
		_autoSend.CheckedChanged += delegate
		{
			_config.AutoSend = _autoSend.Checked;
			SaveConfig();
		};
		_interval.ValueChanged += delegate
		{
			_config.AutoSendSeconds = _interval.Value;
			SaveConfig();
		};
		_sendOnPhase.CheckedChanged += delegate
		{
			_config.SendOnPhaseChange = _sendOnPhase.Checked;
			SaveConfig();
		};
		_includeEvents.CheckedChanged += delegate
		{
			_config.IncludeEvents = _includeEvents.Checked;
			SaveConfig();
		};
		_onlyInGame.CheckedChanged += delegate
		{
			_config.OnlyInGame = _onlyInGame.Checked;
			SaveConfig();
		};
		_includeDead.CheckedChanged += delegate
		{
			_config.IncludeDead = _includeDead.Checked;
			SaveConfig();
		};
		_opacity.ValueChanged += delegate
		{
			Opacity = _opacity.Value / 100.0;
			_config.OpacityPercent = _opacity.Value;
			SaveConfig();
		};
		_reconnect.Click += delegate
		{
			_reader.Reconnect();
			_tracker.Reset();
			_lastVersion = ulong.MaxValue;
			UpdateWebhookStatus(_webhookField.Url, "Reconectando ao jogo...", Theme.Amber);
		};
		_exportCsv.Click += delegate { ExportCsv(); };
		_copyRoster.Click += delegate { CopyRoster(); };
		_openConfig.Click += delegate
		{
			try
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = "explorer.exe",
					Arguments = "\"" + ConfigStore.FolderPath + "\"",
					UseShellExecute = true
				});
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, ex.Message, "punkim external", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
		};
		_copyDiag.Click += delegate { CopyText(_diagnostics.Text); };
		_hideButton.Click += delegate { MinimizePanel(); };
		_exitButton.Click += delegate { RequestExit(); };
		_minButton.Click += delegate { MinimizePanel(); };
		_closeButton.Click += delegate { HidePanel(); };
	}

	private void UpdateSortText()
	{
		string label = _sortMode switch
		{
			SortMode.Team => "EQUIPE",
			SortMode.Name => "NOME",
			SortMode.Color => "COR",
			_ => "STATUS"
		};
		_sortButton.Text = "ORDEM: " + label;
	}

	private void SetPage(PageTab page, bool save)
	{
		_page = page;
		_tabs.SetActive((int)page, false);
		SetVisible(_playerPage, page == PageTab.Players);
		SetVisible(_eventsPage, page == PageTab.Events);
		SetVisible(_webhookPage, page == PageTab.Webhook);
		SetVisible(_settingsPage, page == PageTab.Settings);
		if (page == PageTab.Events)
		{
			_unreadEvents = 0;
			_tabs.SetBadge(1, false);
			_events.ScrollToTop();
		}
		if (save && !_initializing)
		{
			_config.LastTab = (int)page;
			SaveConfig();
		}
		LayoutControls();
		Invalidate();
	}

	private static void SetVisible(Control[] controls, bool visible)
	{
		for (int i = 0; i < controls.Length; i++)
		{
			controls[i].Visible = visible;
		}
	}

	private void LayoutControls()
	{
		if (_statusCard == null)
		{
			return;
		}
		int width = ClientSize.Width;
		int height = ClientSize.Height;
		if (width <= 0 || height <= 0)
		{
			return;
		}
		int contentWidth = width - 48;
		int half = (contentWidth - 8) / 2;
		int contentBottom = height - 76;

		_minButton.SetBounds(width - 64, 8, 24, 24);
		_closeButton.SetBounds(width - 34, 8, 24, 24);
		_tabs.SetBounds(24, 74, contentWidth, 30);
		_statusCard.SetBounds(24, 116, contentWidth, 72);

		_search.SetBounds(24, 202, contentWidth - 92, 30);
		_sortButton.SetBounds(24 + contentWidth - 84, 202, 84, 30);
		_onlyImpostors.SetBounds(24, 240, half, 30);
		_hideUnknown.SetBounds(24 + half + 8, 240, half, 30);
		_showDead.SetBounds(24, 276, half, 30);
		_showDisconnected.SetBounds(24 + half + 8, 276, half, 30);
		_players.SetBounds(24, 314, contentWidth, Math.Max(100, contentBottom - 314));

		_eventsInfo.SetBounds(24, 202, contentWidth - 190, 30);
		_eventsCopy.SetBounds(24 + contentWidth - 180, 202, 84, 30);
		_eventsClear.SetBounds(24 + contentWidth - 88, 202, 88, 30);
		_events.SetBounds(24, 240, contentWidth, Math.Max(100, contentBottom - 240));

		_webhookField.SetBounds(24, 202, contentWidth, 64);
		_webhookTest.SetBounds(24, 276, 96, 30);
		_webhookSend.SetBounds(24 + 104, 276, 124, 30);
		_webhookSave.SetBounds(24 + 236, 276, 96, 30);
		_autoSend.SetBounds(24, 314, half, 30);
		_interval.SetBounds(24 + half + 8, 314, half, 30);
		_sendOnPhase.SetBounds(24, 350, half, 30);
		_includeEvents.SetBounds(24 + half + 8, 350, half, 30);
		_onlyInGame.SetBounds(24, 386, half, 30);
		_includeDead.SetBounds(24 + half + 8, 386, half, 30);
		_webhookStatus.SetBounds(24, 426, contentWidth, 54);
		int webhookAvail = Math.Max(120, contentBottom - 486);
		int webhookInfoHeight = Math.Max(64, Math.Min(96, (webhookAvail - 8) / 2));
		int webhookSafetyHeight = Math.Max(52, Math.Min(100, webhookAvail - 8 - webhookInfoHeight));
		_webhookInfo.SetBounds(24, 486, contentWidth, webhookInfoHeight);
		_webhookSafety.SetBounds(24, 486 + webhookInfoHeight + 8, contentWidth, webhookSafetyHeight);

		_topMost.SetBounds(24, 202, half, 30);
		_streamer.SetBounds(24 + half + 8, 202, half, 30);
		_alertsMeeting.SetBounds(24, 238, half, 30);
		_alertsImpostorDeath.SetBounds(24 + half + 8, 238, half, 30);
		_opacity.SetBounds(24, 274, half, 30);
		_reconnect.SetBounds(24 + half + 8, 274, half, 30);
		_exportCsv.SetBounds(24, 310, half, 30);
		_copyRoster.SetBounds(24 + half + 8, 310, half, 30);
		_openConfig.SetBounds(24, 346, half, 30);
		_copyDiag.SetBounds(24 + half + 8, 346, half, 30);
		_diagnostics.SetBounds(24, 390, contentWidth, 120);
		int settingsAvail = Math.Max(80, contentBottom - 518);
		int limitHeight = Math.Max(72, Math.Min(112, settingsAvail - 8));
		_limitCard.SetBounds(24, 518, contentWidth, limitHeight);
		int shortcutTop = 518 + limitHeight + 8;
		int shortcutHeight = Math.Min(92, contentBottom - shortcutTop);
		if (shortcutHeight >= 54)
		{
			_shortcutCard.SetBounds(24, shortcutTop, contentWidth, shortcutHeight);
			_shortcutCard.Visible = _page == PageTab.Settings;
		}
		else
		{
			_shortcutCard.Visible = false;
		}

		_footerHint.SetBounds(24, height - 56, Math.Max(100, contentWidth - 212), 20);
		_hideButton.SetBounds(width - 232, height - 54, 100, 30);
		_exitButton.SetBounds(width - 124, height - 54, 100, 30);
	}

	private void QueueBackgroundRefresh()
	{
		if (_backgroundTimer != null && _background != null && ClientSize.Width > 0 && ClientSize.Height > 0)
		{
			_backgroundTimer.Stop();
			_backgroundTimer.Start();
		}
	}

	private void RefreshBackground()
	{
		if (_sourceImage == null || ClientSize.Width <= 0 || ClientSize.Height <= 0)
		{
			return;
		}
		Bitmap bitmap = ComposeBackground(_sourceImage, ClientSize);
		Bitmap old = _background;
		_background = bitmap;
		BackgroundImage = bitmap;
		BackgroundImageLayout = ImageLayout.None;
		old?.Dispose();
		Invalidate();
	}

	private void HandleFormClosing(object sender, FormClosingEventArgs e)
	{
		if (!_exitRequested && e.CloseReason != CloseReason.WindowsShutDown)
		{
			e.Cancel = true;
			MinimizePanel();
			return;
		}
		_uiTimer.Stop();
		_hotkeyTimer.Stop();
		_autoTimer.Stop();
		_backgroundTimer.Stop();
		SaveConfig();
		_reader.Stop();
		_tray.Visible = false;
	}

	private void RequestExit()
	{
		_exitRequested = true;
		Close();
	}

	private void MinimizePanel()
	{
		if (!Visible)
		{
			Show();
		}
		WindowState = FormWindowState.Minimized;
	}

	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		UpdateRegion();
		LayoutControls();
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		if (WindowState == FormWindowState.Minimized)
		{
			WindowState = FormWindowState.Normal;
		}
		Activate();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		UpdateRegion();
		LayoutControls();
		QueueBackgroundRefresh();
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics g = e.Graphics;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

		TextRenderer.DrawText(g, "PUNKIM EXTERNAL", _brandFont, new Rectangle(24, 7, 220, 14), Theme.TextFaint, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		TextRenderer.DrawText(g, "BUILD " + GameOffsets.BuildId, _buildFont, new Rectangle(ClientSize.Width - 202, 7, 120, 14), Theme.TextFaint, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		Size size = TextRenderer.MeasureText("PUNKIM ", _titleFont, new Size(1000, 100), TextFormatFlags.NoPadding);
		TextRenderer.DrawText(g, "PUNKIM ", _titleFont, new Point(24, 24), Theme.Text, TextFormatFlags.NoPadding);
		TextRenderer.DrawText(g, "EXTERNAL", _titleFont, new Point(24 + size.Width - 7, 24), Theme.Accent, TextFormatFlags.NoPadding);

		using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(24, 108, 150, 2), Theme.Accent, Color.FromArgb(0, Theme.Accent), 0f))
		{
			g.FillRectangle(brush, 24, 108, 150, 2);
		}

		int footerY = ClientSize.Height - 64;
		using (Pen pen = new Pen(Color.FromArgb(28, 255, 255, 255), 1f))
		{
			g.DrawLine(pen, 24, footerY, ClientSize.Width - 24, footerY);
		}

		TextRenderer.DrawText(g, "v2.0 • " + GameOffsets.BuildLabel, _versionFont, new Rectangle(24, ClientSize.Height - 26, 300, 14), Theme.TextFaint, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

		int gripX = ClientSize.Width - 10;
		int gripY = ClientSize.Height - 10;
		using (Pen pen2 = new Pen(Color.FromArgb(92, 255, 255, 255), 1.2f))
		{
			pen2.StartCap = LineCap.Round;
			pen2.EndCap = LineCap.Round;
			for (int i = 0; i < 3; i++)
			{
				int offset = i * 4;
				g.DrawLine(pen2, gripX - 8 + offset, gripY, gripX, gripY - 8 + offset);
			}
		}

		using GraphicsPath path = DrawUtil.RoundedRect(new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1), 18);
		using Pen pen3 = new Pen(Color.FromArgb(65, 255, 255, 255), 1f);
		g.DrawPath(pen3, path);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left && e.Y < 70 && e.X < ClientSize.Width - 72)
		{
			UiNative.ReleaseCapture();
			UiNative.SendMessage(Handle, 161, new IntPtr(2), IntPtr.Zero);
		}
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 132 && WindowState == FormWindowState.Normal)
		{
			base.WndProc(ref m);
			if (m.Result.ToInt32() == 1)
			{
				long value = m.LParam.ToInt64();
				int x = (short)(value & 0xFFFF);
				int y = (short)((value >> 16) & 0xFFFF);
				Point point = PointToClient(new Point(x, y));
				bool left = point.X <= 8;
				bool right = point.X >= ClientSize.Width - 8;
				bool top = point.Y <= 8;
				bool bottom = point.Y >= ClientSize.Height - 8;
				int result = 0;
				if (top && left)
				{
					result = 13;
				}
				else if (top && right)
				{
					result = 14;
				}
				else if (bottom && left)
				{
					result = 16;
				}
				else if (bottom && right)
				{
					result = 17;
				}
				else if (left)
				{
					result = 10;
				}
				else if (right)
				{
					result = 11;
				}
				else if (top)
				{
					result = 12;
				}
				else if (bottom)
				{
					result = 15;
				}
				if (result != 0)
				{
					m.Result = (IntPtr)result;
				}
			}
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	private void UpdateRegion()
	{
		if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
		{
			return;
		}
		using GraphicsPath path = DrawUtil.RoundedRect(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 18);
		Region old = Region;
		Region = new Region(path);
		old?.Dispose();
	}

	private void PollHotkeys()
	{
		bool insert = (NativeMethods.GetAsyncKeyState(45) & 0x8000) != 0;
		if (insert && !_insertDown)
		{
			if (!Visible || WindowState == FormWindowState.Minimized)
			{
				ShowPanel();
			}
			else
			{
				HidePanel();
			}
		}
		_insertDown = insert;

		bool f8 = (NativeMethods.GetAsyncKeyState(119) & 0x8000) != 0;
		if (f8 && !_f8Down)
		{
			_ = SendWebhookAsync(false);
		}
		_f8Down = f8;

		bool f9 = (NativeMethods.GetAsyncKeyState(120) & 0x8000) != 0;
		if (f9 && !_f9Down)
		{
			_topMost.Checked = !_topMost.Checked;
		}
		_f9Down = f9;
	}

	private void ShowPanel()
	{
		Show();
		WindowState = FormWindowState.Normal;
		TopMost = _topMost.Checked;
		BringToFront();
		Activate();
	}

	private void HidePanel()
	{
		Hide();
		if (!_trayHintShown)
		{
			_trayHintShown = true;
			_tray.ShowBalloonTip(1200, "punkim external", "Pressione Insert para mostrar o painel.", ToolTipIcon.None);
		}
	}

	private void UpdateUi()
	{
		Snapshot snapshot = _reader.GetSnapshot();
		ReaderStats stats = _reader.GetStats();
		if (snapshot.Version != _lastVersion)
		{
			Snapshot previous = _lastSnapshot;
			_lastSnapshot = snapshot;
			_lastVersion = snapshot.Version;
			_statusCard.SetData(snapshot.Phase, snapshot.Status, snapshot.Detail, snapshot.Partial, snapshot.Updated, BuildStatusStats(snapshot, stats));
			List<TrackEvent> events = _tracker.Observe(snapshot, DateTime.Now);
			if (events.Count > 0)
			{
				HandleEvents(events);
			}
			CheckAlerts(previous, snapshot);
			MaybeSendOnPhaseChange(previous, snapshot);
			RebuildPlayerView();
			UpdateDiagnostics(stats);
		}

		_statsTick++;
		if (_statsTick >= 10)
		{
			_statsTick = 0;
			if (_lastSnapshot != null)
			{
				_statusCard.SetData(_lastSnapshot.Phase, _lastSnapshot.Status, _lastSnapshot.Detail, _lastSnapshot.Partial, _lastSnapshot.Updated, BuildStatusStats(_lastSnapshot, stats));
			}
			UpdateDiagnostics(stats);
		}

		if (_filtersDirty)
		{
			_filtersDirty = false;
			RebuildPlayerView();
		}
	}

	private static string BuildStatusStats(Snapshot snapshot, ReaderStats stats)
	{
		string updated = snapshot.Updated == DateTime.MinValue
			? "aguardando o jogo"
			: "atualizado " + snapshot.Updated.ToLocalTime().ToString("HH:mm:ss");
		string players = snapshot.Players.Count == 1 ? "1 jogador" : snapshot.Players.Count + " jogadores";
		string impostors = snapshot.ImpostorCount == 1 ? "1 impostor" : snapshot.ImpostorCount + " impostores";
		return updated + "  •  " + players + "  •  " + impostors + "  •  " + stats.ReadMs + " ms";
	}

	private void HandleEvents(List<TrackEvent> events)
	{
		for (int i = 0; i < events.Count; i++)
		{
			_eventLog.Insert(0, events[i]);
		}
		while (_eventLog.Count > 300)
		{
			_eventLog.RemoveAt(_eventLog.Count - 1);
		}
		RefreshEventView();
		_eventsInfo.SetText(_eventLog.Count == 1 ? "1 EVENTO" : _eventLog.Count + " EVENTOS");
		if (_page != PageTab.Events)
		{
			_unreadEvents += events.Count;
			_tabs.SetBadge(1, true);
		}
	}

	private void CheckAlerts(Snapshot previous, Snapshot current)
	{
		if (previous == null)
		{
			return;
		}
		if (_config.AlertsMeeting && previous.Phase != GamePhase.Meeting && current.Phase == GamePhase.Meeting)
		{
			_tray.ShowBalloonTip(2200, "Reunião convocada", current.ImpostorCount + (current.ImpostorCount == 1 ? " impostor na lista." : " impostores na lista."), ToolTipIcon.Info);
		}
		if (_config.AlertsImpostorDeath)
		{
			List<string> deadImpostors = new List<string>();
			for (int i = 0; i < current.Players.Count; i++)
			{
				PlayerRow row = current.Players[i];
				if (row.Team != Team.Impostor || !row.Dead)
				{
					continue;
				}
				PlayerRow old = FindPlayer(previous, row.Id);
				if (old != null && !old.Dead)
				{
					deadImpostors.Add(row.DisplayName(_config.StreamerMode));
				}
			}
			if (deadImpostors.Count > 0)
			{
				_tray.ShowBalloonTip(2600, "Impostor morto", string.Join(", ", deadImpostors.ToArray()), ToolTipIcon.Warning);
			}
		}
	}

	private static PlayerRow FindPlayer(Snapshot snapshot, int id)
	{
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			if (snapshot.Players[i].Id == id)
			{
				return snapshot.Players[i];
			}
		}
		return null;
	}

	private void MaybeSendOnPhaseChange(Snapshot previous, Snapshot current)
	{
		if (previous == null || !_config.SendOnPhaseChange || _webhookBusy)
		{
			return;
		}
		if (!DiscordWebhook.TryValidateUrl(_webhookField.Url, out _))
		{
			return;
		}
		if (current.Phase == previous.Phase)
		{
			return;
		}
		if (current.Phase == GamePhase.Playing && previous.Phase == GamePhase.Meeting)
		{
			return;
		}
		if (current.Phase == GamePhase.Playing || current.Phase == GamePhase.Meeting || current.Phase == GamePhase.Ended)
		{
			_ = SendWebhookAsync(false);
		}
	}

	private void AutoWebhookTick()
	{
		if (!_config.AutoSend || _webhookBusy)
		{
			return;
		}
		if (_config.OnlyInGame && (_lastSnapshot == null || (_lastSnapshot.Phase != GamePhase.Playing && _lastSnapshot.Phase != GamePhase.Meeting)))
		{
			return;
		}
		if (DateTime.Now - _lastWebhookAttempt < TimeSpan.FromSeconds(Math.Max(10, _config.AutoSendSeconds)))
		{
			return;
		}
		if (!DiscordWebhook.TryValidateUrl(_webhookField.Url, out _))
		{
			return;
		}
		_ = SendWebhookAsync(false);
	}

	private async System.Threading.Tasks.Task SendWebhookAsync(bool test)
	{
		if (_webhookBusy || IsDisposed)
		{
			return;
		}
		string url = _webhookField.Url;
		if (!DiscordWebhook.TryValidateUrl(url, out string error))
		{
			UpdateWebhookStatus(url, error, Theme.Danger);
			if (test)
			{
				_tray.ShowBalloonTip(2200, "Webhook inválido", error, ToolTipIcon.Warning);
			}
			return;
		}

		_webhookBusy = true;
		_lastWebhookAttempt = DateTime.Now;
		SetWebhookBusy(true);
		UpdateWebhookStatus(url, test ? "Enviando teste..." : "Enviando lista...", Theme.Blue);
		string payload;
		try
		{
			payload = DiscordWebhook.BuildPayload(_lastSnapshot ?? new Snapshot(), _config, BuildEventView(), test);
		}
		catch (Exception ex)
		{
			_webhookBusy = false;
			SetWebhookBusy(false);
			UpdateWebhookStatus(url, "Falha ao montar o payload: " + ex.Message, Theme.Danger);
			return;
		}

		WebhookResult result = await DiscordWebhook.SendAsync(url, payload);
		if (IsDisposed)
		{
			return;
		}
		_webhookBusy = false;
		SetWebhookBusy(false);
		if (result.Ok)
		{
			_lastWebhookSent = DateTime.Now;
			_config.WebhookUrl = url;
			SaveConfig();
			string message = (test ? "Teste enviado" : "Lista enviada") + " às " + DateTime.Now.ToString("HH:mm:ss") + ".";
			UpdateWebhookStatus(url, message, Theme.Teal);
			if (test)
			{
				_tray.ShowBalloonTip(2000, "Webhook conectado", "O Discord recebeu o teste do painel.", ToolTipIcon.Info);
			}
		}
		else
		{
			UpdateWebhookStatus(url, result.Message, Theme.Danger);
			if (test)
			{
				_tray.ShowBalloonTip(2600, "Falha no webhook", result.Message, ToolTipIcon.Warning);
			}
		}
	}

	private void SetWebhookBusy(bool busy)
	{
		_webhookTest.Enabled = !busy;
		_webhookSend.Enabled = !busy;
		_webhookSave.Enabled = !busy;
		_interval.Enabled = !busy;
	}

	private void UpdateWebhookStatus(string url, string message, Color color)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			_webhookStatus.SetText("Nenhum webhook configurado. Cole a URL e clique em Testar.", Theme.TextFaint);
			return;
		}
		string prefix = _lastWebhookSent == DateTime.MinValue ? "" : "Último envio: " + _lastWebhookSent.ToString("HH:mm:ss") + "\n";
		_webhookStatus.SetText(prefix + message, color);
	}

	private void RebuildPlayerView()
	{
		Snapshot snapshot = _lastSnapshot;
		if (snapshot == null)
		{
			_players.SetPlayers(new List<PlayerRow>(), 0, false, _config.StreamerMode);
			return;
		}
		string query = _search.Query.Trim();
		bool hasQuery = query.Length > 0;
		List<PlayerRow> view = new List<PlayerRow>();
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			PlayerRow player = snapshot.Players[i];
			if (_config.OnlyImpostors && player.Team != Team.Impostor)
			{
				continue;
			}
			if (!_config.ShowDead && player.Dead)
			{
				continue;
			}
			if (!_config.ShowDisconnected && player.Disconnected)
			{
				continue;
			}
			if (_config.HideUnknown && player.Team == Team.Unknown)
			{
				continue;
			}
			if (hasQuery && !Matches(player, query))
			{
				continue;
			}
			view.Add(player);
		}
		view.Sort(CompareView);
		bool filters = _config.OnlyImpostors || !_config.ShowDead || !_config.ShowDisconnected || _config.HideUnknown || hasQuery;
		_players.SetPlayers(view, snapshot.Players.Count, filters, _config.StreamerMode);
	}

	private static bool Matches(PlayerRow player, string query)
	{
		return Contains(player.Name, query)
			|| Contains(player.Role, query)
			|| Contains(player.ColorName, query)
			|| Contains(player.TeamLabel, query)
			|| Contains("#" + player.Id, query)
			|| Contains(player.Id.ToString(), query);
	}

	private static bool Contains(string text, string query)
	{
		return !string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private int CompareView(PlayerRow a, PlayerRow b)
	{
		switch (_sortMode)
		{
		case SortMode.Name:
			return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
		case SortMode.Color:
			if (a.ColorId != b.ColorId)
			{
				return a.ColorId.CompareTo(b.ColorId);
			}
			return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
		case SortMode.Status:
			if (a.Disconnected != b.Disconnected)
			{
				return a.Disconnected ? 1 : -1;
			}
			if (a.Dead != b.Dead)
			{
				return a.Dead ? 1 : -1;
			}
			return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
		default:
			int teamA = a.Team == Team.Impostor ? 0 : (a.Team == Team.Crew ? 1 : 2);
			int teamB = b.Team == Team.Impostor ? 0 : (b.Team == Team.Crew ? 1 : 2);
			if (teamA != teamB)
			{
				return teamA.CompareTo(teamB);
			}
			if (a.Dead != b.Dead)
			{
				return a.Dead ? 1 : -1;
			}
			if (a.Disconnected != b.Disconnected)
			{
				return a.Disconnected ? 1 : -1;
			}
			return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
		}
	}

	private void UpdateDiagnostics(ReaderStats stats)
	{
		StringBuilder builder = new StringBuilder();
		builder.Append("DIAGNÓSTICO\n");
		builder.Append("Build ").Append(GameOffsets.BuildLabel).Append('\n');
		string pid = stats.Pid == 0 ? "—" : stats.Pid.ToString();
		string module = stats.ModuleBase == 0 ? "—" : "0x" + stats.ModuleBase.ToString("X");
		builder.Append("PID ").Append(pid).Append("  •  módulo ").Append(module).Append("  •  ").Append(stats.ReadMs).Append(" ms  •  ").Append(stats.RpmCalls).Append(" RPM\n");
		if (stats.Supported)
		{
			builder.Append("GameAssembly: OK  •  ").Append(ShortHash(stats.Hash));
		}
		else
		{
			builder.Append("GameAssembly: ").Append(stats.Pid == 0 ? "aguardando" : "não reconhecida  •  " + ShortHash(stats.Hash));
		}
		builder.Append('\n');
		builder.Append("Webhook: ").Append(string.IsNullOrWhiteSpace(_config.WebhookUrl) ? "não configurado" : "configurado");
		if (_lastWebhookSent != DateTime.MinValue)
		{
			builder.Append("  •  último envio ").Append(_lastWebhookSent.ToString("HH:mm:ss"));
		}
		_diagnostics.SetText(builder.ToString());
	}

	private static string ShortHash(string hash)
	{
		if (string.IsNullOrEmpty(hash))
		{
			return "";
		}
		return hash.Length > 16 ? hash.Substring(0, 16) + "…" : hash;
	}

	private void CopyEvents()
	{
		if (_eventLog.Count == 0)
		{
			UpdateWebhookStatus(_webhookField.Url, "Nenhum evento para copiar.", Theme.TextFaint);
			return;
		}
		StringBuilder builder = new StringBuilder();
		builder.AppendLine("Eventos — punkim external among us");
		for (int i = _eventLog.Count - 1; i >= 0; i--)
		{
			TrackEvent item = _eventLog[i];
			builder.Append('[').Append(item.Time.ToString("HH:mm:ss")).Append("] ").AppendLine(EventText(item));
		}
		CopyText(builder.ToString());
	}

	private void RefreshEventView()
	{
		_events.SetEvents(BuildEventView());
	}

	private List<TrackEvent> BuildEventView()
	{
		if (!_config.StreamerMode)
		{
			return _eventLog;
		}
		List<TrackEvent> view = new List<TrackEvent>(_eventLog.Count);
		for (int i = 0; i < _eventLog.Count; i++)
		{
			TrackEvent item = _eventLog[i];
			view.Add(new TrackEvent(item.Time, item.Kind, EventText(item)));
		}
		return view;
	}

	private string EventText(TrackEvent item)
	{
		string text = item.Text ?? "";
		if (!_config.StreamerMode || string.IsNullOrEmpty(item.Subject))
		{
			return text;
		}
		if (text.StartsWith(item.Subject, StringComparison.OrdinalIgnoreCase))
		{
			return PlayerRow.MaskName(item.Subject, item.SubjectId) + text.Substring(item.Subject.Length);
		}
		return text;
	}

	private void ClearEvents()
	{
		_eventLog.Clear();
		RefreshEventView();
		_eventsInfo.SetText("0 EVENTOS");
		_unreadEvents = 0;
		_tabs.SetBadge(1, false);
	}

	private void CopyRoster()
	{
		Snapshot snapshot = _lastSnapshot;
		if (snapshot == null || snapshot.Players.Count == 0)
		{
			UpdateWebhookStatus(_webhookField.Url, "Nenhum jogador para copiar.", Theme.TextFaint);
			return;
		}
		StringBuilder builder = new StringBuilder();
		builder.AppendLine("PUNKIM EXTERNAL — " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
		builder.AppendLine(snapshot.Status + " • " + snapshot.ImpostorCount + " impostores");
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			PlayerRow player = snapshot.Players[i];
			builder.Append('#').Append(player.Id).Append(' ').Append(player.DisplayName(_config.StreamerMode));
			builder.Append(" — ").Append(player.Role).Append(" — ").Append(player.TeamLabel).Append(" — ").Append(player.StatusLabel);
			builder.Append(" — ").Append(player.ColorName).AppendLine();
		}
		CopyText(builder.ToString());
	}

	private void ExportCsv()
	{
		Snapshot snapshot = _lastSnapshot;
		if (snapshot == null || snapshot.Players.Count == 0)
		{
			MessageBox.Show(this, "Nenhum jogador para exportar.", "punkim external", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}
		using SaveFileDialog dialog = new SaveFileDialog
		{
			Filter = "CSV (*.csv)|*.csv",
			FileName = "amongus_roster_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv",
			Title = "Exportar lista de jogadores"
		};
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		try
		{
			StringBuilder builder = new StringBuilder();
			builder.AppendLine("id;nome;cor;funcao;equipe;status;morto;ejetado;desconectado");
			for (int i = 0; i < snapshot.Players.Count; i++)
			{
				PlayerRow player = snapshot.Players[i];
				builder.Append(player.Id).Append(';');
				builder.Append(Csv(player.DisplayName(_config.StreamerMode))).Append(';');
				builder.Append(Csv(player.ColorName)).Append(';');
				builder.Append(Csv(player.Role)).Append(';');
				builder.Append(Csv(player.TeamLabel)).Append(';');
				builder.Append(Csv(player.StatusLabel)).Append(';');
				builder.Append(player.Dead ? "sim" : "nao").Append(';');
				builder.Append(player.WasEjected ? "sim" : "nao").Append(';');
				builder.Append(player.Disconnected ? "sim" : "nao").AppendLine();
			}
			File.WriteAllText(dialog.FileName, builder.ToString(), new UTF8Encoding(true));
			_tray.ShowBalloonTip(1800, "CSV exportado", Path.GetFileName(dialog.FileName), ToolTipIcon.Info);
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, ex.Message, "Falha ao exportar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
	}

	private static string Csv(string text)
	{
		if (text == null)
		{
			return "";
		}
		if (text.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0)
		{
			return "\"" + text.Replace("\"", "\"\"") + "\"";
		}
		return text;
	}

	private static void CopyText(string text)
	{
		try
		{
			if (!string.IsNullOrEmpty(text))
			{
				Clipboard.SetText(text);
			}
		}
		catch
		{
		}
	}

	private void SaveConfig()
	{
		if (_initializing)
		{
			return;
		}
		_config.WebhookUrl = _webhookField.Url;
		_config.OnlyImpostors = _onlyImpostors.Checked;
		_config.ShowDead = _showDead.Checked;
		_config.ShowDisconnected = _showDisconnected.Checked;
		_config.HideUnknown = _hideUnknown.Checked;
		_config.TopMost = _topMost.Checked;
		_config.StreamerMode = _streamer.Checked;
		_config.AlertsMeeting = _alertsMeeting.Checked;
		_config.AlertsImpostorDeath = _alertsImpostorDeath.Checked;
		_config.AutoSend = _autoSend.Checked;
		_config.SendOnPhaseChange = _sendOnPhase.Checked;
		_config.IncludeEvents = _includeEvents.Checked;
		_config.OnlyInGame = _onlyInGame.Checked;
		_config.IncludeDead = _includeDead.Checked;
		_config.AutoSendSeconds = _interval.Value;
		_config.OpacityPercent = _opacity.Value;
		_config.SortMode = (int)_sortMode;
		_config.LastTab = (int)_page;
		try
		{
			Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
			if (bounds.Width > 0 && bounds.Height > 0)
			{
				_config.WindowX = bounds.X;
				_config.WindowY = bounds.Y;
				_config.HasWindowPosition = true;
			}
		}
		catch
		{
		}
		ConfigStore.Save(_config);
	}

	private static Image LoadSplash()
	{
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("splash.jpg");
			if (stream == null)
			{
				return null;
			}
			using Image image = Image.FromStream(stream);
			return new Bitmap(image);
		}
		catch
		{
			return null;
		}
	}

	private static Icon LoadAppIcon()
	{
		try
		{
			Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			if (icon != null)
			{
				return icon;
			}
		}
		catch
		{
		}
		return SystemIcons.Application;
	}

	private static Bitmap ComposeBackground(Image source, Size size)
	{
		Bitmap bitmap = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height));
		using Graphics g = Graphics.FromImage(bitmap);
		g.InterpolationMode = InterpolationMode.HighQualityBicubic;
		g.PixelOffsetMode = PixelOffsetMode.HighQuality;
		g.SmoothingMode = SmoothingMode.HighQuality;
		if (source != null)
		{
			float scale = Math.Max((float)size.Width / source.Width, (float)size.Height / source.Height);
			int width = (int)Math.Ceiling(source.Width * scale);
			int height = (int)Math.Ceiling(source.Height * scale);
			int x = (size.Width - width) / 2;
			int y = (size.Height - height) / 2;
			g.DrawImage(source, new Rectangle(x, y, width, height));
		}
		else
		{
			using LinearGradientBrush fallback = new LinearGradientBrush(new Rectangle(0, 0, size.Width, size.Height), Color.FromArgb(24, 12, 16), Theme.Background, 90f);
			g.FillRectangle(fallback, 0, 0, size.Width, size.Height);
		}

		using (SolidBrush overlay = new SolidBrush(Color.FromArgb(78, 5, 6, 10)))
		{
			g.FillRectangle(overlay, 0, 0, size.Width, size.Height);
		}
		using (LinearGradientBrush gradient = new LinearGradientBrush(new Rectangle(0, 0, size.Width, size.Height), Color.Black, Color.Black, 90f))
		{
			ColorBlend blend = new ColorBlend
			{
				Colors = new[]
				{
					Color.FromArgb(232, 3, 4, 7),
					Color.FromArgb(148, 3, 4, 7),
					Color.FromArgb(108, 3, 4, 7),
					Color.FromArgb(190, 3, 4, 7),
					Color.FromArgb(248, 3, 4, 7)
				},
				Positions = new[] { 0f, 0.18f, 0.46f, 0.72f, 1f }
			};
			gradient.InterpolationColors = blend;
			g.FillRectangle(gradient, 0, 0, size.Width, size.Height);
		}

		DrawUtil.FillGlow(g, new Rectangle(-170, -170, 560, 560), Theme.Accent, 72);
		DrawUtil.FillGlow(g, new Rectangle(size.Width - 240, size.Height - 260, 480, 480), Theme.Blue, 22);

		using (GraphicsPath path = new GraphicsPath())
		{
			path.AddEllipse(-100, -130, size.Width + 200, size.Height + 260);
			using PathGradientBrush brush = new PathGradientBrush(path);
			brush.CenterColor = Color.FromArgb(0, 0, 0, 0);
			brush.SurroundColors = new[] { Color.FromArgb(130, 0, 0, 0) };
			g.FillPath(brush, path);
		}
		return bitmap;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_uiTimer?.Stop();
			_uiTimer?.Dispose();
			_hotkeyTimer?.Stop();
			_hotkeyTimer?.Dispose();
			_autoTimer?.Stop();
			_autoTimer?.Dispose();
			_backgroundTimer?.Stop();
			_backgroundTimer?.Dispose();
			_reader?.Dispose();
			if (_tray != null)
			{
				_tray.Visible = false;
				_tray.Dispose();
			}
			_trayMenu?.Dispose();
			_toolTip?.Dispose();
			_background?.Dispose();
			_sourceImage?.Dispose();
			_titleFont?.Dispose();
			_brandFont?.Dispose();
			_buildFont?.Dispose();
			_versionFont?.Dispose();
		}
		base.Dispose(disposing);
	}
}
