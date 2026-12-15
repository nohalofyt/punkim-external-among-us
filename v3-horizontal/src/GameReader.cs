using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Punkim
{
    internal sealed class GameReader : IDisposable
    {
        private Process _process;
        private IntPtr _handle = IntPtr.Zero;
        private int _pid;
        private ulong _moduleBase;
        private ulong _moduleEnd;
        private long _moduleSize;
        private string _attachStatus = "Procurando Among Us...";
        private bool _supported;
        private DateTime _lastAttachAttempt = DateTime.MinValue;

        private Thread _thread;
        private volatile bool _running;
        private readonly object _gate = new object();
        private Snapshot _latest;

        private readonly Dictionary<int, ulong> _classCache = new Dictionary<int, ulong>();
        private ulong _playerControlClass;
        private ulong _playerControlStatics;
        private DateTime _lastClassScan = DateTime.MinValue;
        private int _classScanAttempts;
        private string _espStatus = "";

        private readonly byte[] _buf8 = new byte[8];
        private readonly byte[] _buf4 = new byte[4];
        private readonly byte[] _buf2 = new byte[2];
        private readonly byte[] _buf1 = new byte[1];

        private static readonly object HashGate = new object();
        private static string _hashPath;
        private static DateTime _hashWrite;
        private static long _hashLength;
        private static string _hashValue;

        public event Action<Snapshot> SnapshotReady;

        public Snapshot Latest
        {
            get
            {
                lock (_gate)
                    return _latest;
            }
        }

        public int ProcessId
        {
            get { return _pid; }
        }

        public void Start()
        {
            if (_running)
                return;
            _running = true;
            _thread = new Thread(Worker);
            _thread.IsBackground = true;
            _thread.Name = "punkim-reader";
            _thread.Start();
        }

        public void Stop()
        {
            _running = false;
            Thread t = _thread;
            if (t != null && t.IsAlive)
                t.Join(1500);
            CloseProcess();
        }

        public void Dispose()
        {
            Stop();
        }

        private void Worker()
        {
            while (_running)
            {
                Snapshot snap;
                try
                {
                    snap = ReadOnce();
                }
                catch (Exception ex)
                {
                    CloseProcess();
                    snap = new Snapshot();
                    snap.Phase = GamePhase.Disconnected;
                    snap.Status = "Erro de leitura: " + ex.Message;
                }

                lock (_gate)
                    _latest = snap;

                Action<Snapshot> handler = SnapshotReady;
                if (handler != null)
                {
                    try { handler(snap); }
                    catch { }
                }

                Thread.Sleep(50);
            }
        }

        private bool Attach()
        {
            _lastAttachAttempt = DateTime.UtcNow;
            Process[] list = Process.GetProcessesByName("Among Us");
            if (list == null || list.Length == 0)
            {
                _attachStatus = "Among Us nao encontrado. Abra o jogo.";
                return false;
            }

            Process target = null;
            for (int i = 0; i < list.Length; i++)
            {
                if (target == null)
                    target = list[i];
                else
                    list[i].Dispose();
            }

            try
            {
                ProcessModule gameModule = null;
                foreach (ProcessModule module in target.Modules)
                {
                    if (string.Equals(module.ModuleName, "GameAssembly.dll", StringComparison.OrdinalIgnoreCase))
                    {
                        gameModule = module;
                        break;
                    }
                }
                if (gameModule == null)
                {
                    _attachStatus = "GameAssembly.dll ainda nao foi carregada.";
                    target.Dispose();
                    return false;
                }

                string file = gameModule.FileName;
                ulong baseAddress = (ulong)gameModule.BaseAddress.ToInt64();
                long moduleSize = gameModule.ModuleMemorySize;

                string hash = ComputeHashCached(file);
                if (!string.Equals(hash, GameOffsets.ExpectedHash, StringComparison.OrdinalIgnoreCase))
                {
                    _attachStatus = "GameAssembly.dll nao corresponde a build " + GameOffsets.BuildId + ".";
                    target.Dispose();
                    return false;
                }

                IntPtr handle = NativeMethods.OpenProcess(
                    NativeMethods.PROCESS_VM_READ | NativeMethods.PROCESS_QUERY_INFORMATION,
                    false,
                    target.Id);
                if (handle == IntPtr.Zero)
                {
                    handle = NativeMethods.OpenProcess(
                        NativeMethods.PROCESS_VM_READ | NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION,
                        false,
                        target.Id);
                }
                if (handle == IntPtr.Zero)
                {
                    _attachStatus = "Sem permissao para ler o processo (tente executar como administrador).";
                    target.Dispose();
                    return false;
                }

                _process = target;
                _pid = target.Id;
                _handle = handle;
                _moduleBase = baseAddress;
                _moduleSize = moduleSize;
                _moduleEnd = baseAddress + (ulong)moduleSize;
                _supported = true;
                _attachStatus = "Conectado. Lendo memoria...";
                _classCache.Clear();
                _playerControlClass = 0;
                _playerControlStatics = 0;
                _classScanAttempts = 0;
                _lastClassScan = DateTime.MinValue;
                return true;
            }
            catch (Exception ex)
            {
                _attachStatus = "Falha ao abrir o jogo: " + ex.Message;
                target.Dispose();
                CloseProcess();
                return false;
            }
        }

        private Snapshot ReadOnce()
        {
            Snapshot snap = new Snapshot();

            if (_handle == IntPtr.Zero)
            {
                if ((DateTime.UtcNow - _lastAttachAttempt).TotalSeconds < 2)
                {
                    snap.Phase = GamePhase.Disconnected;
                    snap.Status = _attachStatus;
                    return snap;
                }
                if (!Attach())
                {
                    snap.Phase = GamePhase.Disconnected;
                    snap.Status = _attachStatus;
                    return snap;
                }
            }

            if (!_supported)
            {
                snap.Phase = GamePhase.Unsupported;
                snap.Status = _attachStatus;
                return snap;
            }

            ulong client = ReadStaticInstance(GameOffsets.RvaAmongUsClientTypeInfo, "AmongUsClient");
            if (client == 0)
            {
                snap.Phase = GamePhase.Loading;
                snap.Status = "Aguardando o jogo carregar...";
                return snap;
            }

            int gameState = ReadI32(client + GameOffsets.OffAmongUsClientGameState);

            if (gameState == 0)
            {
                snap.Phase = GamePhase.Menu;
                snap.Status = "Menu principal.";
                return snap;
            }
            if (gameState == 3)
            {
                snap.Phase = GamePhase.Ended;
                snap.Status = "Partida encerrada.";
                return snap;
            }
            if (gameState != 1 && gameState != 2)
            {
                snap.Phase = GamePhase.Menu;
                snap.Status = "Estado de jogo: " + gameState.ToString(CultureInfo.InvariantCulture);
                return snap;
            }

            ulong meeting = ReadStaticInstance(GameOffsets.RvaMeetingHudTypeInfo, "MeetingHud");
            if (gameState == 1)
            {
                snap.Phase = GamePhase.Lobby;
                snap.Status = "Lobby / pratica.";
            }
            else
            {
                snap.Phase = meeting != 0 ? GamePhase.Meeting : GamePhase.Playing;
                snap.Status = meeting != 0 ? "Reuniao em andamento." : "Partida em andamento.";
            }

            ulong gameData = ReadStaticInstance(GameOffsets.RvaGameDataTypeInfo, "GameData");
            if (gameData == 0)
            {
                snap.Phase = GamePhase.Loading;
                snap.Status = "Carregando dados da partida...";
                snap.Partial = true;
                return snap;
            }

            ulong list = ReadU64(gameData + GameOffsets.OffGameDataAllPlayers);
            if (!IsUserPointer(list))
            {
                snap.Status = "Lista de jogadores indisponivel.";
                snap.Partial = true;
                snap.Detail = "GameData.AllPlayers nao e um ponteiro valido.";
                return snap;
            }

            ulong items = ReadU64(list + GameOffsets.OffListItems);
            int count = ReadI32(list + GameOffsets.OffListSize);
            if (!IsUserPointer(items) || count < 0)
            {
                snap.Status = "Dados dos jogadores invalidos.";
                snap.Partial = true;
                snap.Detail = "Lista com itens/count invalidos.";
                return snap;
            }
            if (count > GameOffsets.MaxPlayers)
            {
                count = GameOffsets.MaxPlayers;
                snap.Partial = true;
            }

            for (int i = 0; i < count; i++)
            {
                ulong info = ReadU64(items + GameOffsets.OffArrayData + (ulong)i * 8UL);
                if (!IsUserPointer(info))
                {
                    snap.Partial = true;
                    continue;
                }
                PlayerRow row = ReadPlayer(info);
                if (row == null)
                {
                    snap.Partial = true;
                    continue;
                }
                snap.Players.Add(row);
            }

            ResolveLocalPlayer(snap, client);

            for (int i = 0; i < snap.Players.Count; i++)
            {
                PlayerRow row = snap.Players[i];
                if (row.Control == 0)
                    continue;
                float x;
                float y;
                if (ReadPosition(row.Control, out x, out y))
                {
                    row.HasPosition = true;
                    row.X = x;
                    row.Y = y;
                    if (row.IsLocal)
                    {
                        snap.HasLocal = true;
                        snap.LocalX = x;
                        snap.LocalY = y;
                    }
                }
            }

            if (snap.HasLocal)
            {
                snap.EspReady = true;
                if (_espStatus.Length == 0)
                    _espStatus = "Leitura pronta.";
                snap.EspStatus = _espStatus;
            }
            else
            {
                snap.EspReady = false;
                if (snap.Players.Count == 0)
                    snap.EspStatus = "Sem jogadores na sala.";
                else if (_espStatus.Length != 0)
                    snap.EspStatus = _espStatus;
                else
                    snap.EspStatus = "Jogador local nao identificado; nomes desligados.";
            }

            if (snap.Detail == null)
                snap.Detail = "";
            snap.Updated = DateTime.UtcNow;
            return snap;
        }

        private PlayerRow ReadPlayer(ulong info)
        {
            PlayerRow row = new PlayerRow();
            row.Info = info;
            row.Id = ReadU8(info + GameOffsets.OffPlayerId);
            row.ClientId = ReadI32(info + GameOffsets.OffPlayerClientId);
            row.RoleType = ReadU16(info + GameOffsets.OffPlayerRoleType);
            row.Role = RoleName(row.RoleType);
            row.Disconnected = ReadU8(info + GameOffsets.OffPlayerDisconnected) != 0;
            row.Dead = ReadU8(info + GameOffsets.OffPlayerIsDead) != 0;
            row.WasEjected = ReadU8(info + GameOffsets.OffPlayerWasEjected) != 0;

            Team team = Team.Unknown;
            ulong role = ReadU64(info + GameOffsets.OffPlayerRole);
            if (IsUserPointer(role))
            {
                int teamType = ReadI32(role + GameOffsets.OffRoleTeamType);
                if (teamType == 1)
                    team = Team.Crew;
                else if (teamType == 2)
                    team = Team.Impostor;
            }
            if (team == Team.Unknown && (row.RoleType == 1 || row.RoleType == 7))
                team = Team.Impostor;
            row.Team = team;

            ulong outfit = ReadU64(info + GameOffsets.OffPlayerOutfits);
            row.Outfit = outfit;
            row.ColorId = 0;
            row.Name = null;

            if (IsUserPointer(outfit))
            {
                ulong entries = ReadU64(outfit + GameOffsets.OffDictionaryEntries);
                int entriesCount = ReadI32(outfit + GameOffsets.OffDictionaryCount);
                if (IsUserPointer(entries) && entriesCount > 0)
                {
                    int limit = Math.Min(entriesCount, 16);
                    ulong chosen = 0;
                    for (int i = 0; i < limit; i++)
                    {
                        ulong entry = entries + GameOffsets.OffArrayData + (ulong)i * (ulong)GameOffsets.DictionaryEntrySize;
                        int key = ReadI32(entry + GameOffsets.OffDictEntryKey);
                        ulong value = ReadU64(entry + GameOffsets.OffDictEntryValue);
                        if (!IsUserPointer(value))
                            continue;
                        chosen = value;
                        if (key == 0)
                            break;
                    }
                    if (chosen != 0)
                    {
                        row.ColorId = ReadI32(chosen + GameOffsets.OffOutfitColorId);
                        ulong namePtr = ReadU64(chosen + GameOffsets.OffOutfitName);
                        row.Name = ReadIL2CppString(namePtr, GameOffsets.MaxStringChars);
                    }
                }
            }

            if (string.IsNullOrEmpty(row.Name))
                row.Name = "Jogador " + row.Id.ToString(CultureInfo.InvariantCulture);

            ulong control = ReadU64(info + GameOffsets.OffPlayerObject);
            if (IsUserPointer(control))
            {
                ulong back = ReadU64(control + GameOffsets.OffPlayerControlCachedPlayerData);
                if (back == info)
                    row.Control = control;
            }

            return row;
        }

        private void ResolveLocalPlayer(Snapshot snap, ulong client)
        {
            _espStatus = "";

            if (EnsurePlayerControlClass())
            {
                if (_playerControlStatics == 0)
                    _playerControlStatics = ReadU64(_playerControlClass + GameOffsets.OffIl2CppClassStaticFields);

                if (IsUserPointer(_playerControlStatics))
                {
                    ulong local = ReadU64(_playerControlStatics);
                    if (IsUserPointer(local))
                    {
                        ulong info = ReadU64(local + GameOffsets.OffPlayerControlCachedPlayerData);
                        if (IsUserPointer(info) && ReadU64(info + GameOffsets.OffPlayerObject) == local)
                        {
                            int id = ReadU8(info + GameOffsets.OffPlayerId);
                            PlayerRow row = FindById(snap.Players, id);
                            if (row != null)
                            {
                                row.IsLocal = true;
                                _espStatus = "Leitura pronta (PlayerControl.LocalPlayer).";
                                return;
                            }
                        }
                    }
                }
            }

            List<PlayerRow> inputCandidates = new List<PlayerRow>();
            for (int i = 0; i < snap.Players.Count; i++)
            {
                PlayerRow row = snap.Players[i];
                if (row.Control == 0)
                    continue;
                ulong physics = ReadU64(row.Control + GameOffsets.OffPlayerControlMyPhysics);
                if (!IsUserPointer(physics))
                    continue;
                ulong input = ReadU64(physics + GameOffsets.OffPlayerPhysicsInputHandler);
                if (!IsUserPointer(input))
                    continue;
                ulong klass = ReadU64(input);
                if (IsUserPointer(klass))
                    inputCandidates.Add(row);
            }
            if (inputCandidates.Count == 1)
            {
                inputCandidates[0].IsLocal = true;
                _espStatus = "Leitura pronta (heuristica de input local).";
                return;
            }

            int clientId;
            if (TryReadClientId(client, snap.Players, out clientId))
            {
                PlayerRow row = FindByClientId(snap.Players, clientId);
                if (row != null)
                {
                    row.IsLocal = true;
                    _espStatus = "Leitura pronta (ClientId).";
                    return;
                }
            }

            _espStatus = "Local nao identificado: nomes desligados. Lista continua.";
        }

        private bool EnsurePlayerControlClass()
        {
            if (_playerControlClass != 0)
                return true;

            int cooldown = _classScanAttempts < 4 ? 4 : 30;
            if ((DateTime.UtcNow - _lastClassScan).TotalSeconds < cooldown)
                return false;

            _lastClassScan = DateTime.UtcNow;
            _classScanAttempts++;

            ulong gameDataClass = ResolveClass(GameOffsets.RvaGameDataTypeInfo, "GameData");
            if (gameDataClass == 0)
                return false;

            byte[] section = new byte[GameOffsets.SizeDataSection];
            byte[] chunk = new byte[65536];
            for (int offset = 0; offset < section.Length; offset += chunk.Length)
            {
                int size = Math.Min(chunk.Length, section.Length - offset);
                ulong address = _moduleBase + (ulong)(GameOffsets.RvaDataSection + offset);
                if (ReadBytes(address, chunk, size))
                    Buffer.BlockCopy(chunk, 0, section, offset, size);
            }

            for (int offset = 0; offset + 8 <= section.Length; offset += 8)
            {
                ulong candidate = BitConverter.ToUInt64(section, offset);
                if (!IsUserPointer(candidate))
                    continue;
                if (candidate >= _moduleBase && candidate < _moduleEnd)
                    continue;

                ulong image = ReadU64(candidate);
                if (!IsUserPointer(image))
                    continue;

                ulong namePtr = ReadU64(candidate + GameOffsets.OffIl2CppClassName);
                if (!IsUserPointer(namePtr))
                    continue;
                if (!CStringEquals(namePtr, "PlayerControl", 32))
                    continue;

                ulong statics = ReadU64(candidate + GameOffsets.OffIl2CppClassStaticFields);
                if (!IsUserPointer(statics))
                    continue;

                _playerControlClass = candidate;
                _playerControlStatics = statics;
                return true;
            }

            return false;
        }

        private bool TryReadClientId(ulong client, List<PlayerRow> players, out int clientId)
        {
            clientId = 0;
            bool found = false;
            for (int offset = 0x88; offset <= 0xA4; offset += 4)
            {
                int gameId = ReadI32(client + (ulong)offset);
                int hostId = ReadI32(client + (ulong)offset + 4);
                int candidate = ReadI32(client + (ulong)offset + 8);

                if (gameId < 10000 || gameId > 99999999)
                    continue;
                if (hostId < 0 || hostId > 127)
                    continue;
                if (candidate < 0 || candidate > 127)
                    continue;
                if (!HasClient(players, candidate))
                    continue;
                if (hostId != candidate && !HasClient(players, hostId))
                    continue;

                clientId = candidate;
                found = true;
            }
            return found;
        }

        private static bool HasClient(List<PlayerRow> players, int clientId)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].ClientId == clientId)
                    return true;
            }
            return false;
        }

        private static PlayerRow FindById(List<PlayerRow> players, int id)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id == id)
                    return players[i];
            }
            return null;
        }

        private static PlayerRow FindByClientId(List<PlayerRow> players, int clientId)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].ClientId == clientId)
                    return players[i];
            }
            return null;
        }

        private bool ReadPosition(ulong control, out float x, out float y)
        {
            x = 0f;
            y = 0f;
            ulong transform = ReadU64(control + GameOffsets.OffPlayerControlNetTransform);
            if (!IsUserPointer(transform))
                return false;
            ulong owner = ReadU64(transform + GameOffsets.OffCustomNetworkTransformMyPlayer);
            if (owner != control)
                return false;

            x = ReadF32(transform + GameOffsets.OffCustomNetworkTransformLastPosition);
            y = ReadF32(transform + GameOffsets.OffCustomNetworkTransformLastPosition + 4);
            if ((x == 0f && y == 0f) || !IsPlausiblePosition(x, y))
            {
                float sentX = ReadF32(transform + GameOffsets.OffCustomNetworkTransformLastPosSent);
                float sentY = ReadF32(transform + GameOffsets.OffCustomNetworkTransformLastPosSent + 4);
                if ((sentX != 0f || sentY != 0f) && IsPlausiblePosition(sentX, sentY))
                {
                    x = sentX;
                    y = sentY;
                }
            }
            return IsPlausiblePosition(x, y);
        }

        private static bool IsPlausiblePosition(float x, float y)
        {
            if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y))
                return false;
            if (Math.Abs(x) > 200f || Math.Abs(y) > 200f)
                return false;
            return true;
        }

        private ulong ReadStaticInstance(int rva, string expectedName)
        {
            ulong klass = ResolveClass(rva, expectedName);
            if (klass == 0)
                return 0;
            ulong statics = ReadU64(klass + GameOffsets.OffIl2CppClassStaticFields);
            if (!IsUserPointer(statics))
                return 0;
            ulong instance = ReadU64(statics);
            return IsUserPointer(instance) ? instance : 0;
        }

        private ulong ResolveClass(int rva, string expectedName)
        {
            ulong cached;
            if (_classCache.TryGetValue(rva, out cached))
                return cached;

            ulong candidate = ReadU64(_moduleBase + (ulong)rva);
            if (!IsUserPointer(candidate))
                return 0;

            ulong namePtr = ReadU64(candidate + GameOffsets.OffIl2CppClassName);
            if (!IsUserPointer(namePtr))
                return 0;
            if (!CStringEquals(namePtr, expectedName, 64))
                return 0;

            _classCache[rva] = candidate;
            return candidate;
        }

        private bool CStringEquals(ulong address, string expected, int maxLength)
        {
            byte[] buffer = new byte[maxLength];
            if (!ReadBytes(address, buffer, buffer.Length))
                return false;
            int length = 0;
            while (length < buffer.Length && buffer[length] != 0)
                length++;
            string text = Encoding.UTF8.GetString(buffer, 0, length);
            return string.Equals(text, expected, StringComparison.Ordinal);
        }

        private string ReadCString(ulong address, int maxLength)
        {
            byte[] buffer = new byte[maxLength];
            if (!ReadBytes(address, buffer, buffer.Length))
                return "";
            int length = 0;
            while (length < buffer.Length && buffer[length] != 0)
                length++;
            return Encoding.UTF8.GetString(buffer, 0, length);
        }

        private string ReadIL2CppString(ulong address, int maxChars)
        {
            if (!IsUserPointer(address))
                return null;
            int length = ReadI32(address + GameOffsets.OffStringLength);
            if (length <= 0 || length > maxChars)
                return null;
            byte[] buffer = new byte[length * 2];
            if (!ReadBytes(address + GameOffsets.OffStringChars, buffer, buffer.Length))
                return null;
            return Encoding.Unicode.GetString(buffer, 0, buffer.Length);
        }

        private bool IsUserPointer(ulong value)
        {
            return value >= GameOffsets.MinUserPointer && value <= GameOffsets.MaxUserPointer;
        }

        private bool ReadBytes(ulong address, byte[] buffer, int size)
        {
            IntPtr read;
            return NativeMethods.ReadProcessMemory(
                _handle,
                new IntPtr((long)address),
                buffer,
                new IntPtr(size),
                out read) && read.ToInt64() == size;
        }

        private ulong ReadU64(ulong address)
        {
            if (ReadBytes(address, _buf8, 8))
                return BitConverter.ToUInt64(_buf8, 0);
            return 0;
        }

        private int ReadI32(ulong address)
        {
            if (ReadBytes(address, _buf4, 4))
                return BitConverter.ToInt32(_buf4, 0);
            return 0;
        }

        private uint ReadU32(ulong address)
        {
            if (ReadBytes(address, _buf4, 4))
                return BitConverter.ToUInt32(_buf4, 0);
            return 0;
        }

        private ushort ReadU16(ulong address)
        {
            if (ReadBytes(address, _buf2, 2))
                return BitConverter.ToUInt16(_buf2, 0);
            return 0;
        }

        private byte ReadU8(ulong address)
        {
            if (ReadBytes(address, _buf1, 1))
                return _buf1[0];
            return 0;
        }

        private float ReadF32(ulong address)
        {
            if (ReadBytes(address, _buf4, 4))
                return BitConverter.ToSingle(_buf4, 0);
            return 0f;
        }

        private void CloseProcess()
        {
            if (_handle != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(_handle);
                _handle = IntPtr.Zero;
            }
            if (_process != null)
            {
                try { _process.Dispose(); }
                catch { }
                _process = null;
            }
            _pid = 0;
            _supported = false;
            _classCache.Clear();
            _playerControlClass = 0;
            _playerControlStatics = 0;
            _espStatus = "";
        }

        private static string ComputeHashCached(string path)
        {
            DateTime write = File.GetLastWriteTimeUtc(path);
            FileInfo info = new FileInfo(path);
            long length = info.Length;

            lock (HashGate)
            {
                if (_hashValue != null &&
                    string.Equals(_hashPath, path, StringComparison.OrdinalIgnoreCase) &&
                    _hashWrite == write && _hashLength == length)
                    return _hashValue;
            }

            string hash = ComputeHash(path);
            lock (HashGate)
            {
                _hashPath = path;
                _hashWrite = write;
                _hashLength = length;
                _hashValue = hash;
            }
            return hash;
        }

        private static string ComputeHash(string path)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1024 * 1024))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(stream);
                StringBuilder text = new StringBuilder(digest.Length * 2);
                for (int i = 0; i < digest.Length; i++)
                    text.Append(digest[i].ToString("X2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        internal static string RoleName(int role)
        {
            switch (role)
            {
                case 0: return "Tripulante";
                case 1: return "Impostor";
                case 2: return "Cientista";
                case 3: return "Engenheiro";
                case 4: return "Anjo da Guarda";
                case 5: return "Metamorfo";
                case 6: return "Tripulante Fantasma";
                case 7: return "Impostor Fantasma";
                case 8: return "Foliao";
                case 9: return "Espectro";
                case 10: return "Rastreador";
                case 12: return "Detetive";
                case 18: return "Vibora";
                case 19: return "Juiz";
                case 21: return "Guia Espiritual";
                default: return "Funcao " + role.ToString(CultureInfo.InvariantCulture);
            }
        }
    }
}
