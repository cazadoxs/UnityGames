using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Pacto.Core;

namespace Pacto.Net
{
    /// <summary>
    /// Enlace de red para dos jugadores en la misma red local (LAN), por TCP.
    ///
    /// Funciona por "lockstep": los dos ordenadores ejecutan exactamente la misma simulación determinista
    /// y solo se mandan lo que deciden los jugadores (cartas elegidas, cambios de cartas y cuándo usar el poder).
    /// Cada paso de combate lleva la decisión de los dos con un pequeño retardo (<see cref="Delay"/> pasos,
    /// unos 200 ms) para que la red tenga tiempo de entregarla; si algo no ha llegado, la batalla espera.
    ///
    /// Mensajes (una línea de texto cada uno):
    ///   HELLO version semilla mapa líder nombre   (el anfitrión al conectar)
    ///   HI líder nombre                            (respuesta del invitado)
    ///   PICK ronda carta hueco | REROLL ronda      (draft)
    ///   I ronda paso poder(0/1)                    (combate)
    ///   BYE
    /// </summary>
    public sealed class Lockstep : IDisposable
    {
        public const int Port = 7777, Version = 1, Delay = 6;

        public bool IsHost { get; }
        public bool Connected => _client != null && _client.Connected && !_closed;
        public bool Closed => _closed;
        public string Error { get; private set; }

        // datos del saludo
        public int Seed { get; private set; }
        public MapId Map { get; private set; }
        public LeaderId RemoteLeader { get; private set; }
        public string RemoteName { get; private set; } = "Rival";
        public bool Ready { get; private set; }

        TcpListener _listener;
        TcpClient _client;
        StreamWriter _writer;
        Thread _reader;
        volatile bool _closed;
        readonly object _sendLock = new object();
        readonly ConcurrentQueue<string> _inbox = new ConcurrentQueue<string>();

        // combate: entradas por paso
        readonly Dictionary<int, bool> _localIn = new Dictionary<int, bool>();
        // las del rival se guardan por ronda: pueden llegar antes de que aquí empiece ese combate
        readonly Dictionary<long, bool> _remoteIn = new Dictionary<long, bool>();
        static long Key(int round, int step) => (long)round * 1000000 + step;
        int _battleRound = -1, _committed = -1;
        bool _pendingPower;
        // draft: acciones del rival por ronda
        readonly Queue<string[]> _draft = new Queue<string[]>();

        readonly LeaderId _myLeader;
        readonly string _myName;

        Lockstep(bool host, LeaderId leader, string name)
        {
            IsHost = host;
            _myLeader = leader;
            _myName = Clean(name);
        }

        static string Clean(string s) => string.IsNullOrWhiteSpace(s) ? "Jugador" : s.Replace(' ', '_').Replace('\n', '_');

        // ------------------------------------------------------------------ conexión
        /// <summary>Abre una partida y espera (en segundo plano) a que se conecte el invitado.</summary>
        public static Lockstep Host(int seed, MapId map, LeaderId leader, string name, int port = Port)
        {
            var l = new Lockstep(true, leader, name) { Seed = seed, Map = map };
            try
            {
                l._listener = new TcpListener(IPAddress.Any, port);
                l._listener.Start();
                l._listener.BeginAcceptTcpClient(ar =>
                {
                    try
                    {
                        if (l._closed) return;
                        l.Attach(l._listener.EndAcceptTcpClient(ar));
                        l.Send($"HELLO {Version} {seed} {(int)map} {(int)leader} {l._myName}");
                    }
                    catch (Exception e) { l.Fail(e.Message); }
                }, null);
            }
            catch (Exception e) { l.Fail(e.Message); }
            return l;
        }

        /// <summary>Se une a la partida de otro ordenador (en segundo plano).</summary>
        public static Lockstep Join(string ip, LeaderId leader, string name, int port = Port)
        {
            var l = new Lockstep(false, leader, name);
            var c = new TcpClient { NoDelay = true };
            try
            {
                c.BeginConnect(ip, port, ar =>
                {
                    try
                    {
                        c.EndConnect(ar);
                        l.Attach(c);
                    }
                    catch (Exception e) { l.Fail("No se pudo conectar: " + e.Message); }
                }, null);
            }
            catch (Exception e) { l.Fail(e.Message); }
            return l;
        }

        void Attach(TcpClient c)
        {
            c.NoDelay = true;
            _client = c;
            var s = c.GetStream();
            _writer = new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            var reader = new StreamReader(s, new UTF8Encoding(false));
            _reader = new Thread(() =>
            {
                try
                {
                    string line;
                    while (!_closed && (line = reader.ReadLine()) != null) _inbox.Enqueue(line);
                }
                catch (Exception e) { if (!_closed) Error = e.Message; }
                _closed = true;
            }) { IsBackground = true, Name = "pacto-red" };
            _reader.Start();
        }

        void Fail(string msg)
        {
            Error = msg;
            _closed = true;
        }

        void Send(string line)
        {
            if (_writer == null || _closed) return;
            try { lock (_sendLock) _writer.WriteLine(line); }
            catch (Exception e) { Fail(e.Message); }
        }

        /// <summary>Lee los mensajes recibidos. Llamar una vez por fotograma desde el hilo principal.</summary>
        public void Poll()
        {
            while (_inbox.TryDequeue(out var line))
            {
                var a = line.Split(' ');
                switch (a[0])
                {
                    case "HELLO":
                        if (a.Length < 6 || int.Parse(a[1]) != Version) { Fail("Versión distinta del juego"); return; }
                        Seed = int.Parse(a[2]);
                        Map = (MapId)int.Parse(a[3]);
                        RemoteLeader = (LeaderId)int.Parse(a[4]);
                        RemoteName = a[5].Replace('_', ' ');
                        Send($"HI {(int)_myLeader} {_myName}");
                        Ready = true;
                        break;
                    case "HI":
                        RemoteLeader = (LeaderId)int.Parse(a[1]);
                        RemoteName = a[2].Replace('_', ' ');
                        Ready = true;
                        break;
                    case "PICK":
                    case "REROLL":
                        _draft.Enqueue(a);
                        break;
                    case "I":
                        int r = int.Parse(a[1]);
                        if (r >= _battleRound) _remoteIn[Key(r, int.Parse(a[2]))] = a[3] == "1";
                        break;
                    case "BYE":
                        _closed = true;
                        if (Error == null) Error = "El rival se ha desconectado";
                        break;
                }
            }
        }

        /// <summary>Equipo del que juega en este ordenador: el anfitrión abajo (Player), el invitado arriba (Enemy).</summary>
        public Team Me => IsHost ? Team.Player : Team.Enemy;

        // ------------------------------------------------------------------ draft
        public void SendPick(int round, CardId id, int slot) => Send($"PICK {round} {(int)id} {slot}");
        public void SendReroll(int round) => Send($"REROLL {round}");

        /// <summary>Aplica al partido las elecciones del rival que hayan llegado para esta ronda.</summary>
        public int ApplyRemoteDraft(Match m)
        {
            int n = 0;
            var rival = Me.Other();
            while (_draft.Count > 0)
            {
                var a = _draft.Peek();
                int round = int.Parse(a[1]);
                if (round > m.Round) break;          // todavía no hemos llegado a esa ronda
                _draft.Dequeue();
                if (round < m.Round) continue;
                if (a[0] == "REROLL") m.Reroll(rival);
                else m.Pick(rival, (CardId)int.Parse(a[2]), int.Parse(a[3]), out _);
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ combate
        /// <summary>Prepara un combate nuevo: los primeros pasos van sin poder.</summary>
        public void BeginBattle(int round)
        {
            _battleRound = round;
            _localIn.Clear();
            var old = new List<long>();
            foreach (var k in _remoteIn.Keys) if (k < Key(round, 0)) old.Add(k);
            foreach (var k in old) _remoteIn.Remove(k);
            _committed = -1;
            _pendingPower = false;
            for (int s = 0; s < Delay; s++) Commit(s, false);
        }

        /// <summary>El jugador local ha pulsado su poder; se enviará en el próximo paso confirmado.</summary>
        public void RequestPower() => _pendingPower = true;

        void Commit(int step, bool power)
        {
            _localIn[step] = power;
            _committed = step;
            Send($"I {_battleRound} {step} {(power ? 1 : 0)}");
        }

        /// <summary>
        /// Intenta obtener las entradas de los dos jugadores para el paso indicado. Devuelve false si falta la del
        /// rival (la batalla debe esperar). Al obtenerlas confirma ya la entrada local de <c>step + Delay</c>.
        /// </summary>
        public bool TryStep(int step, out bool localPower, out bool remotePower)
        {
            localPower = remotePower = false;
            while (_committed < step + Delay)
            {
                bool p = _pendingPower;
                _pendingPower = false;
                Commit(_committed + 1, p);
            }
            if (!_remoteIn.TryGetValue(Key(_battleRound, step), out remotePower)) return false;
            _localIn.TryGetValue(step, out localPower);
            _localIn.Remove(step);
            _remoteIn.Remove(Key(_battleRound, step));
            return true;
        }

        public void Dispose()
        {
            if (!_closed) Send("BYE");
            _closed = true;
            try { _listener?.Stop(); } catch { }
            try { _client?.Close(); } catch { }
        }

        /// <summary>Direcciones IPv4 de este ordenador, para decírselas al otro jugador.</summary>
        public static List<string> LocalAddresses()
        {
            var list = new List<string>();
            // primero las interfaces de red (en Android el nombre del equipo no suele resolver a la IP de la wifi)
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        var a = ua.Address;
                        if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) && !list.Contains(a.ToString())) list.Add(a.ToString());
                    }
                }
            }
            catch { }
            if (list.Count > 0) return list;
            try
            {
                foreach (var a in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) list.Add(a.ToString());
            }
            catch { }
            if (list.Count == 0) list.Add("127.0.0.1");
            return list;
        }
    }
}
