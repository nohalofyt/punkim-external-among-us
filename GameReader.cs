using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Punkim;

internal sealed class GameReader : IDisposable
{
	private struct PageInfo
	{
		public ulong End;

		public bool Readable;
	}

	private readonly object _gate = new object();

	private readonly object _statsGate = new object();

	private Snapshot _snapshot = new Snapshot();

	private ReaderStats _stats = new ReaderStats();

	private Thread _thread;

	private volatile bool _running;

	private IntPtr _process = IntPtr.Zero;

	private int _pid;

	private ulong _moduleBase;

	private string _modulePath = "";

	private bool _supported;

	private string _attachStatus = "Procurando Among Us...";

	private DateTime _lastAttachAttempt = DateTime.MinValue;

	private DateTime _lastAliveCheck = DateTime.MinValue;

	private DateTime _pageCacheCleared = DateTime.UtcNow;

	private volatile bool _reconnectRequested;

	private string _currentHash = "";

	private string _cachedHashPath = "";

	private long _cachedHashLength = -1;

	private DateTime _cachedHashWrite = DateTime.MinValue;

	private string _cachedHash = "";

	private readonly Dictionary<int, ulong> _classCache = new Dictionary<int, ulong>();

	private readonly Dictionary<int, ulong> _staticCache = new Dictionary<int, ulong>();

	private readonly Dictionary<ulong, PageInfo> _pageCache = new Dictionary<ulong, PageInfo>();

	private readonly byte[] _scratch = new byte[16];

	private readonly Stopwatch _watch = new Stopwatch();

	private long _rpmCalls;

	public void Start()
	{
		if (!_running)
		{
			_running = true;
			_thread = new Thread(Worker);
			_thread.IsBackground = true;
			_thread.Name = "punkim-reader";
			_thread.Start();
		}
	}

	public void Stop()
	{
		_running = false;
		try
		{
			_thread?.Join(1800);
		}
		catch
		{
		}
		CloseProcess();
	}

	public void Reconnect()
	{
		_reconnectRequested = true;
	}

	public Snapshot GetSnapshot()
	{
		lock (_gate)
		{
			return _snapshot;
		}
	}

	public ReaderStats GetStats()
	{
		lock (_statsGate)
		{
			return _stats.Clone();
		}
	}

	public void Dispose()
	{
		Stop();
	}

	private void Worker()
	{
		while (_running)
		{
			if (_reconnectRequested)
			{
				_reconnectRequested = false;
				CloseProcess();
				ResetCaches();
				_lastAttachAttempt = DateTime.MinValue;
				_attachStatus = "Reconectando...";
			}
			Snapshot snapshot;
			try
			{
				snapshot = ReadOnce();
			}
			catch (Exception ex)
			{
				snapshot = new Snapshot
				{
					Phase = GamePhase.Disconnected,
					Status = "Falha ao acessar o jogo: " + ex.Message,
					Updated = DateTime.UtcNow
				};
			}
			lock (_gate)
			{
				_snapshot = snapshot;
			}
			UpdateStats(snapshot);
			int delay = DelayFor(snapshot.Phase);
			if (_running)
			{
				Thread.Sleep(delay);
			}
		}
	}

	private static int DelayFor(GamePhase phase)
	{
		return phase switch
		{
			GamePhase.Playing => 150,
			GamePhase.Meeting => 150,
			GamePhase.Loading => 200,
			GamePhase.Lobby => 260,
			GamePhase.Menu => 500,
			GamePhase.Ended => 400,
			_ => 750
		};
	}

	private Snapshot ReadOnce()
	{
		_watch.Restart();
		long callsBefore = Interlocked.Read(ref _rpmCalls);
		Snapshot snapshot = new Snapshot
		{
			Updated = DateTime.UtcNow
		};

		DateTime now = DateTime.UtcNow;
		if (now - _pageCacheCleared > TimeSpan.FromSeconds(1.5))
		{
			_pageCache.Clear();
			_pageCacheCleared = now;
		}

		if (_process != IntPtr.Zero && now - _lastAliveCheck > TimeSpan.FromSeconds(1.0))
		{
			_lastAliveCheck = now;
			try
			{
				using Process process = Process.GetProcessById(_pid);
				if (process.HasExited)
				{
					CloseProcess();
				}
			}
			catch
			{
				CloseProcess();
			}
		}

		if (_process == IntPtr.Zero)
		{
			if (now - _lastAttachAttempt < TimeSpan.FromSeconds(2.0))
			{
				snapshot.Phase = GamePhase.Disconnected;
				snapshot.Status = _attachStatus;
				FinishSnapshot(snapshot, callsBefore);
				return snapshot;
			}
			_lastAttachAttempt = now;
			if (!Attach())
			{
				snapshot.Phase = GamePhase.Disconnected;
				snapshot.Status = _attachStatus;
				FinishSnapshot(snapshot, callsBefore);
				return snapshot;
			}
		}

		if (!_supported)
		{
			snapshot.Phase = GamePhase.Unsupported;
			snapshot.Status = _attachStatus;
			snapshot.Detail = "Build não reconhecida";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		}

		ulong client = ReadInstance(GameOffsets.RvaAmongUsClientTypeInfo);
		if (client == 0)
		{
			snapshot.Phase = GamePhase.Menu;
			snapshot.Status = "Aguardando o jogo carregar...";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		}

		int state = ReadI32(client + GameOffsets.OffAmongUsClientGameState);
		switch (state)
		{
		case 0:
			snapshot.Phase = GamePhase.Menu;
			snapshot.Status = "Menu principal.";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		case 1:
			snapshot.Phase = GamePhase.Lobby;
			snapshot.Status = "Aguardando o início da partida.";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		case 3:
			snapshot.Phase = GamePhase.Ended;
			snapshot.Status = "Partida encerrada.";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		case 2:
			break;
		default:
			snapshot.Phase = GamePhase.Menu;
			snapshot.Status = "Estado de jogo desconhecido: " + state;
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		}

		ulong meeting = ReadInstance(GameOffsets.RvaMeetingHudTypeInfo);
		snapshot.Phase = meeting != 0 ? GamePhase.Meeting : GamePhase.Playing;
		snapshot.Status = snapshot.Phase == GamePhase.Meeting ? "Reunião em andamento." : "Partida em andamento.";

		ulong gameData = ReadInstance(GameOffsets.RvaGameDataTypeInfo);
		if (gameData == 0)
		{
			snapshot.Phase = GamePhase.Loading;
			snapshot.Status = "Carregando dados da partida...";
			snapshot.Partial = true;
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		}

		ulong list = ReadU64(gameData + GameOffsets.OffGameDataAllPlayers);
		if (!ValidObject(list))
		{
			snapshot.Partial = true;
			snapshot.Detail = "Lista de jogadores indisponível";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		}

		ulong items = ReadU64(list + GameOffsets.OffListItems);
		int count = ReadI32(list + GameOffsets.OffListSize);
		if (!ValidObject(items) || count < 0)
		{
			snapshot.Partial = true;
			snapshot.Detail = "Dados dos jogadores inválidos";
			FinishSnapshot(snapshot, callsBefore);
			return snapshot;
		}
		if (count > GameOffsets.MaxPlayers)
		{
			count = GameOffsets.MaxPlayers;
			snapshot.Partial = true;
		}

		byte[] pointers = count > 0 ? ReadBlock(items + GameOffsets.OffArrayData, 32 + count * 8) : null;
		for (int i = 0; i < count; i++)
		{
			ulong player = 0;
			if (pointers != null)
			{
				player = BitConverter.ToUInt64(pointers, 32 + i * 8);
			}
			else
			{
				player = ReadU64(items + GameOffsets.OffArrayData + (ulong)(i * 8));
			}
			if (!ValidObject(player))
			{
				snapshot.Partial = true;
				continue;
			}
			PlayerRow row = ReadPlayer(player);
			if (row == null)
			{
				snapshot.Partial = true;
				continue;
			}
			snapshot.Players.Add(row);
			if (row.Team == Team.Impostor)
			{
				snapshot.ImpostorCount++;
			}
			if (!row.Disconnected)
			{
				snapshot.ConnectedCount++;
			}
			if (!row.Dead)
			{
				snapshot.AliveCount++;
			}
		}

		snapshot.Players.Sort(ComparePlayers);
		if (snapshot.Players.Count == 0)
		{
			snapshot.Status = snapshot.Phase == GamePhase.Playing
				? "Partida em andamento. Lista ainda vazia."
				: "Reunião em andamento. Lista ainda vazia.";
		}
		else
		{
			string players = snapshot.Players.Count == 1 ? "1 jogador" : snapshot.Players.Count + " jogadores";
			snapshot.Status = players + (snapshot.Phase == GamePhase.Playing ? " na partida." : " na reunião.");
			if (snapshot.ImpostorCount > 0)
			{
				snapshot.Detail = snapshot.ImpostorCount == 1 ? "1 impostor" : snapshot.ImpostorCount + " impostores";
			}
		}

		FinishSnapshot(snapshot, callsBefore);
		return snapshot;
	}

	private void FinishSnapshot(Snapshot snapshot, long callsBefore)
	{
		_watch.Stop();
		snapshot.ReadMs = (int)_watch.ElapsedMilliseconds;
		snapshot.RpmCalls = (int)(Interlocked.Read(ref _rpmCalls) - callsBefore);
		snapshot.Version = ComputeVersion(snapshot);
	}

	private static int ComparePlayers(PlayerRow a, PlayerRow b)
	{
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

	private bool Attach()
	{
		CloseProcess();
		_supported = false;
		_moduleBase = 0;
		_modulePath = "";
		_currentHash = "";
		ResetCaches();

		Process[] processes = Process.GetProcessesByName("Among Us");
		if (processes.Length == 0)
		{
			_attachStatus = "Among Us não está aberto.";
			return false;
		}

		string denied = "";
		for (int i = 0; i < processes.Length; i++)
		{
			Process process = processes[i];
			try
			{
				_pid = process.Id;
			}
			catch
			{
				continue;
			}
			_process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryInformation | NativeMethods.ProcessVmRead, false, _pid);
			if (_process == IntPtr.Zero)
			{
				denied = "Não foi possível abrir o Among Us (tente executar como administrador).";
				continue;
			}

			IntPtr snapshot = NativeMethods.CreateToolhelp32Snapshot(NativeMethods.Th32csSnapModule | NativeMethods.Th32csSnapModule32, _pid);
			if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1))
			{
				denied = "Falha ao acessar os módulos do jogo.";
				CloseProcess();
				continue;
			}

			bool found = false;
			NativeMethods.ModuleEntry32W entry = default;
			entry.dwSize = (uint)Marshal.SizeOf(typeof(NativeMethods.ModuleEntry32W));
			bool ok = NativeMethods.Module32FirstW(snapshot, ref entry);
			while (ok)
			{
				if (string.Equals(entry.szModule, "GameAssembly.dll", StringComparison.OrdinalIgnoreCase))
				{
					_moduleBase = (ulong)entry.modBaseAddr.ToInt64();
					_modulePath = entry.szExePath;
					found = true;
					break;
				}
				ok = NativeMethods.Module32NextW(snapshot, ref entry);
			}
			NativeMethods.CloseHandle(snapshot);

			if (!found || _moduleBase == 0)
			{
				denied = "GameAssembly.dll não encontrado.";
				CloseProcess();
				continue;
			}

			_attachStatus = "Verificando a versão do jogo...";
			string hash = ComputeSha256(_modulePath);
			_currentHash = hash;
			_supported = string.Equals(hash, GameOffsets.ExpectedHash, StringComparison.OrdinalIgnoreCase);
			if (!_supported)
			{
				_attachStatus = string.IsNullOrEmpty(hash)
					? "Versão não reconhecida — não foi possível ler o GameAssembly.dll."
					: "Versão não reconhecida — hash " + ShortHash(hash) + ".";
				return true;
			}

			_attachStatus = "Conexão ativa.";
			ResetCaches();
			return true;
		}

		_attachStatus = string.IsNullOrEmpty(denied) ? "Among Us não está aberto." : denied;
		return false;
	}

	private static string ShortHash(string hash)
	{
		if (string.IsNullOrEmpty(hash))
		{
			return "";
		}
		return hash.Length > 12 ? hash.Substring(0, 12) : hash;
	}

	private void CloseProcess()
	{
		if (_process != IntPtr.Zero)
		{
			NativeMethods.CloseHandle(_process);
			_process = IntPtr.Zero;
		}
		_pid = 0;
		_moduleBase = 0;
		_supported = false;
		_attachStatus = "Among Us não está aberto.";
	}

	private void ResetCaches()
	{
		_classCache.Clear();
		_staticCache.Clear();
		_pageCache.Clear();
	}

	private string ComputeSha256(string path)
	{
		try
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return "";
			}
			FileInfo info = new FileInfo(path);
			if (_cachedHashPath == path && _cachedHashLength == info.Length && _cachedHashWrite == info.LastWriteTimeUtc)
			{
				return _cachedHash;
			}
			using SHA256 sha = SHA256.Create();
			using FileStream stream = File.OpenRead(path);
			byte[] array = sha.ComputeHash(stream);
			StringBuilder builder = new StringBuilder(array.Length * 2);
			for (int i = 0; i < array.Length; i++)
			{
				builder.Append(array[i].ToString("X2"));
			}
			_cachedHashPath = path;
			_cachedHashLength = info.Length;
			_cachedHashWrite = info.LastWriteTimeUtc;
			_cachedHash = builder.ToString();
			return _cachedHash;
		}
		catch
		{
			return "";
		}
	}

	private ulong ReadInstance(int rva)
	{
		ulong klass;
		if (!_classCache.TryGetValue(rva, out klass) || klass == 0)
		{
			klass = ReadU64(_moduleBase + (ulong)rva);
			if (!ValidHeapPointer(klass))
			{
				return 0;
			}
			_classCache[rva] = klass;
		}

		ulong statics;
		if (!_staticCache.TryGetValue(rva, out statics) || statics == 0)
		{
			statics = ReadU64(klass + GameOffsets.OffIl2CppClassStaticFields);
			if (!ValidHeapPointer(statics))
			{
				_classCache.Remove(rva);
				return 0;
			}
			_staticCache[rva] = statics;
		}

		ulong instance = ReadU64(statics);
		if (!ValidObject(instance))
		{
			return 0;
		}
		if (ReadU64(instance) != klass)
		{
			_classCache.Remove(rva);
			_staticCache.Remove(rva);
			return 0;
		}
		return instance;
	}

	private PlayerRow ReadPlayer(ulong player)
	{
		PlayerRow row = new PlayerRow();
		byte[] block = ReadBlock(player, GameOffsets.PlayerBlockSize);
		ulong rolePointer;
		ulong outfitsPointer;
		if (block != null)
		{
			row.Id = block[GameOffsets.OffPlayerId];
			row.RoleType = BitConverter.ToUInt16(block, GameOffsets.OffPlayerRoleType);
			row.Disconnected = block[GameOffsets.OffPlayerDisconnected] != 0;
			row.Dead = block[GameOffsets.OffPlayerIsDead] != 0;
			row.WasEjected = block[GameOffsets.OffPlayerWasEjected] != 0;
			rolePointer = BitConverter.ToUInt64(block, GameOffsets.OffPlayerRole);
			outfitsPointer = BitConverter.ToUInt64(block, GameOffsets.OffPlayerOutfits);
		}
		else
		{
			row.Id = ReadU8(player + GameOffsets.OffPlayerId);
			row.RoleType = ReadU16(player + GameOffsets.OffPlayerRoleType);
			row.Disconnected = ReadU8(player + GameOffsets.OffPlayerDisconnected) != 0;
			row.Dead = ReadU8(player + GameOffsets.OffPlayerIsDead) != 0;
			row.WasEjected = ReadU8(player + GameOffsets.OffPlayerWasEjected) != 0;
			rolePointer = ReadU64(player + GameOffsets.OffPlayerRole);
			outfitsPointer = ReadU64(player + GameOffsets.OffPlayerOutfits);
		}

		row.Role = RoleName(row.RoleType);

		if (ValidObject(rolePointer))
		{
			switch (ReadI32(rolePointer + GameOffsets.OffRoleTeamType))
			{
			case 1:
				row.Team = Team.Impostor;
				break;
			case 0:
				row.Team = Team.Crew;
				break;
			}
		}

		if (ValidObject(outfitsPointer))
		{
			byte[] header = ReadBlock(outfitsPointer + GameOffsets.OffDictionaryEntries, 16);
			ulong entries;
			int count;
			if (header != null)
			{
				entries = BitConverter.ToUInt64(header, 0);
				count = BitConverter.ToInt32(header, 8);
			}
			else
			{
				entries = ReadU64(outfitsPointer + GameOffsets.OffDictionaryEntries);
				count = ReadI32(outfitsPointer + GameOffsets.OffDictionaryCount);
			}

			if (ValidObject(entries) && count > 0 && count <= 8)
			{
				byte[] entriesBlock = ReadBlock(entries + GameOffsets.OffArrayData, count * GameOffsets.DictionaryEntrySize);
				for (int i = 0; i < count; i++)
				{
					int key;
					ulong value;
					if (entriesBlock != null)
					{
						int offset = i * GameOffsets.DictionaryEntrySize;
						key = BitConverter.ToInt32(entriesBlock, offset + GameOffsets.OffDictEntryKey);
						value = BitConverter.ToUInt64(entriesBlock, offset + GameOffsets.OffDictEntryValue);
					}
					else
					{
						ulong entryAddress = entries + GameOffsets.OffArrayData + (ulong)(i * GameOffsets.DictionaryEntrySize);
						key = ReadI32(entryAddress + GameOffsets.OffDictEntryKey);
						value = ReadU64(entryAddress + GameOffsets.OffDictEntryValue);
					}

					if (!ValidObject(value) || (key != 0 && !string.IsNullOrEmpty(row.Name)))
					{
						continue;
					}

					byte[] outfit = ReadBlock(value, GameOffsets.OutfitBlockSize);
					if (outfit != null)
					{
						row.ColorId = BitConverter.ToInt32(outfit, GameOffsets.OffOutfitColorId);
						ulong namePointer = BitConverter.ToUInt64(outfit, GameOffsets.OffOutfitName);
						row.Name = ReadString(namePointer);
					}
					else
					{
						row.ColorId = ReadI32(value + GameOffsets.OffOutfitColorId);
						row.Name = ReadString(ReadU64(value + GameOffsets.OffOutfitName));
					}
					if (key == 0)
					{
						break;
					}
				}
			}
		}

		if (string.IsNullOrEmpty(row.Name))
		{
			row.Name = "Jogador " + row.Id;
		}
		row.Name = CleanName(row.Name);
		return row;
	}

	private static string CleanName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		StringBuilder builder = new StringBuilder(name.Length);
		for (int i = 0; i < name.Length && builder.Length < 64; i++)
		{
			char c = name[i];
			if (c == '\r' || c == '\n' || c == '\t')
			{
				builder.Append(' ');
			}
			else if (!char.IsControl(c))
			{
				builder.Append(c);
			}
		}
		return builder.ToString();
	}

	private bool ValidHeapPointer(ulong address)
	{
		return address >= GameOffsets.MinUserPointer && address <= GameOffsets.MaxUserPointer && (address & 7) == 0;
	}

	private bool ValidObject(ulong address)
	{
		return ValidHeapPointer(address) && IsReadable(address, 16);
	}

	private bool IsReadable(ulong address, int size)
	{
		if (address < GameOffsets.MinUserPointer || address > GameOffsets.MaxUserPointer)
		{
			return false;
		}
		ulong end = address + (ulong)size;
		if (end < address)
		{
			return false;
		}
		for (ulong page = address & ~0xFFFUL; page < end; page += 0x1000UL)
		{
			if (!_pageCache.TryGetValue(page, out PageInfo info))
			{
				if (!QueryPage(page, out info))
				{
					return false;
				}
				_pageCache[page] = info;
			}
			if (!info.Readable)
			{
				return false;
			}
		}
		return true;
	}

	private bool QueryPage(ulong page, out PageInfo info)
	{
		info = default;
		if (_process == IntPtr.Zero)
		{
			return false;
		}
		UIntPtr result = NativeMethods.VirtualQueryEx(
			_process,
			new IntPtr((long)page),
			out NativeMethods.MemoryBasicInformation memory,
			new IntPtr(Marshal.SizeOf(typeof(NativeMethods.MemoryBasicInformation))));
		if (result == UIntPtr.Zero)
		{
			return false;
		}
		ulong baseAddress = (ulong)memory.BaseAddress.ToInt64();
		ulong regionSize = (ulong)memory.RegionSize.ToInt64();
		ulong end = baseAddress + regionSize;
		if (end < baseAddress)
		{
			end = ulong.MaxValue;
		}
		bool readable = memory.State == NativeMethods.MemCommit
			&& (memory.Protect & NativeMethods.PageNoAccess) == 0
			&& (memory.Protect & NativeMethods.PageGuard) == 0;
		info.End = end;
		info.Readable = readable;
		return true;
	}

	private bool ReadInto(ulong address, byte[] buffer, int size)
	{
		if (_process == IntPtr.Zero || size <= 0 || address < GameOffsets.MinUserPointer || address > GameOffsets.MaxUserPointer)
		{
			return false;
		}
		Interlocked.Increment(ref _rpmCalls);
		if (!NativeMethods.ReadProcessMemory(_process, new IntPtr((long)address), buffer, new IntPtr(size), out IntPtr read) || read.ToInt64() != size)
		{
			return false;
		}
		return true;
	}

	private byte[] ReadBlock(ulong address, int size)
	{
		if (size <= 0 || size > 8192)
		{
			return null;
		}
		byte[] buffer = new byte[size];
		return ReadInto(address, buffer, size) ? buffer : null;
	}

	private ulong ReadU64(ulong address)
	{
		return ReadInto(address, _scratch, 8) ? BitConverter.ToUInt64(_scratch, 0) : 0;
	}

	private int ReadI32(ulong address)
	{
		return ReadInto(address, _scratch, 4) ? BitConverter.ToInt32(_scratch, 0) : 0;
	}

	private ushort ReadU16(ulong address)
	{
		return ReadInto(address, _scratch, 2) ? BitConverter.ToUInt16(_scratch, 0) : (ushort)0;
	}

	private byte ReadU8(ulong address)
	{
		return ReadInto(address, _scratch, 1) ? _scratch[0] : (byte)0;
	}

	private string ReadString(ulong address)
	{
		if (!ValidObject(address))
		{
			return "";
		}
		int length = ReadI32(address + GameOffsets.OffStringLength);
		if (length <= 0)
		{
			return "";
		}
		if (length > GameOffsets.MaxStringChars)
		{
			length = GameOffsets.MaxStringChars;
		}
		byte[] bytes = new byte[length * 2];
		if (!ReadInto(address + GameOffsets.OffStringChars, bytes, bytes.Length))
		{
			return "";
		}
		return Encoding.Unicode.GetString(bytes).Replace("\0", "");
	}

	private static string RoleName(int role)
	{
		return role switch
		{
			0 => "Tripulante",
			1 => "Impostor",
			2 => "Cientista",
			3 => "Engenheiro",
			4 => "Anjo da Guarda",
			5 => "Metamorfo",
			6 => "Tripulante Fantasma",
			7 => "Impostor Fantasma",
			8 => "Folião",
			9 => "Espectro",
			10 => "Rastreador",
			12 => "Detetive",
			18 => "Víbora",
			19 => "Juiz",
			21 => "Guia Espiritual",
			_ => "Função " + role
		};
	}

	private static ulong ComputeVersion(Snapshot snapshot)
	{
		ulong hash = 14695981039346656037UL;
		hash = MixInt(hash, (int)snapshot.Phase);
		hash = MixInt(hash, snapshot.Partial ? 1 : 0);
		hash = MixString(hash, snapshot.Status);
		hash = MixString(hash, snapshot.Detail);
		hash = MixInt(hash, snapshot.Players.Count);
		for (int i = 0; i < snapshot.Players.Count; i++)
		{
			PlayerRow player = snapshot.Players[i];
			hash = MixInt(hash, player.Id);
			hash = MixInt(hash, player.ColorId);
			hash = MixInt(hash, player.RoleType);
			hash = MixInt(hash, (int)player.Team);
			hash = MixInt(hash, (player.Dead ? 1 : 0) | (player.Disconnected ? 2 : 0) | (player.WasEjected ? 4 : 0));
			hash = MixString(hash, player.Name);
		}
		return hash;
	}

	private static ulong MixInt(ulong hash, int value)
	{
		unchecked
		{
			hash ^= (uint)value;
			hash *= 1099511628211UL;
			return hash;
		}
	}

	private static ulong MixString(ulong hash, string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return MixInt(hash, 0);
		}
		unchecked
		{
			for (int i = 0; i < value.Length; i++)
			{
				hash ^= value[i];
				hash *= 1099511628211UL;
			}
			return hash;
		}
	}

	private void UpdateStats(Snapshot snapshot)
	{
		lock (_statsGate)
		{
			_stats.Pid = _pid;
			_stats.ModuleBase = _moduleBase;
			_stats.Supported = _supported;
			_stats.AttachStatus = _attachStatus;
			_stats.Hash = _currentHash;
			_stats.ReadMs = snapshot.ReadMs;
			_stats.RpmCalls = snapshot.RpmCalls;
			_stats.Players = snapshot.Players.Count;
			_stats.TotalReads++;
		}
	}
}
