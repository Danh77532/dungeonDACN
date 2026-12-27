using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonDACN.Networking
{
    /// <summary>
    /// Built-in P2P Online Co-op Lobby & HUD overlay (toggle with F9 or top-right button).
    /// Works in any scene without requiring manual Canvas setup.
    /// </summary>
    public class P2PLobbyUI : MonoBehaviour
    {
        [SerializeField] bool showPanel;

        string _playerName = "Adventurer";
        string _roomName = "Dungeon Co-op";
        string _joinIp = "127.0.0.1";
        string _portStr = "7777";
        bool _scanningLan;
        Vector2 _lanScroll;

        GUIStyle _boxStyle;
        GUIStyle _headerStyle;
        GUIStyle _labelStyle;
        GUIStyle _buttonStyle;
        GUIStyle _pillStyle;
        bool _stylesInit;

        void Update()
        {
            if (DungeonDACN.UI.MainMenuUI.Instance?.IsOpen == true || RestHall.Active || DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
                TogglePanel();
#else
            if (Input.GetKeyDown(KeyCode.F9))
                TogglePanel();
#endif
        }

        void TogglePanel()
        {
            showPanel = !showPanel;
            var net = P2PNetworkManager.Instance;
            if (!showPanel && _scanningLan && net != null)
            {
                _scanningLan = false;
                net.StopLanDiscovery();
            }
        }

        void EnsureStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(14, 14, 14, 14)
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.45f, 0.92f, 1f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = Color.white }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };

            _pillStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
        }

        void OnGUI()
        {
            if (DungeonDACN.UI.MainMenuUI.Instance != null && DungeonDACN.UI.MainMenuUI.Instance.IsOpen)
                return;

            var net = P2PNetworkManager.Instance;
            if (net == null) return;

            EnsureStyles();

            if (!showPanel) return;

            float width = 370f;
            float height = 470f;
            Rect panelRect = new Rect(Screen.width - width - 12f, 16f, width, height);

            GUILayout.BeginArea(panelRect, _boxStyle);
            GUILayout.Label("ONLINE CO-OP (P2P UDP)", _headerStyle);
            GUILayout.Label($"Status: {net.StatusMessage}", _labelStyle);
            GUILayout.Space(6);

            if (net.Role == P2PRole.Offline)
            {
                DrawOfflineControls(net);
            }
            else
            {
                DrawConnectedControls(net);
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close [F9]", _buttonStyle, GUILayout.Height(28)))
                TogglePanel();

            GUILayout.EndArea();
        }

        void DrawOfflineControls(P2PNetworkManager net)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Player Name:", _labelStyle, GUILayout.Width(95));
            _playerName = GUILayout.TextField(_playerName, 20);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Port:", _labelStyle, GUILayout.Width(95));
            _portStr = GUILayout.TextField(_portStr, 6, GUILayout.Width(70));
            GUILayout.EndHorizontal();

            if (!int.TryParse(_portStr, out int port) || port < 1024 || port > 65535)
                port = P2PTransport.DefaultGamePort;

            GUILayout.Space(8);
            GUILayout.Label("--- Host Room ---", _headerStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Room Name:", _labelStyle, GUILayout.Width(95));
            _roomName = GUILayout.TextField(_roomName, 24);
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Create P2P Room (Host)", _buttonStyle, GUILayout.Height(30)))
            {
                StopLanScanIfActive(net);
                net.HostRoom(_roomName, _playerName, port);
            }

            GUILayout.Space(10);
            GUILayout.Label("--- Join Room (Direct IP) ---", _headerStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Host IP:", _labelStyle, GUILayout.Width(95));
            _joinIp = GUILayout.TextField(_joinIp, 40);
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Join IP:Port", _buttonStyle, GUILayout.Height(30)))
            {
                StopLanScanIfActive(net);
                net.JoinRoom(_joinIp, port, _playerName);
            }

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("--- LAN Rooms ---", _headerStyle);
            if (GUILayout.Button(_scanningLan ? "Stop Scan" : "Scan LAN", _buttonStyle, GUILayout.Width(95)))
            {
                _scanningLan = !_scanningLan;
                if (_scanningLan) net.StartLanDiscovery();
                else net.StopLanDiscovery();
            }
            GUILayout.EndHorizontal();

            _lanScroll = GUILayout.BeginScrollView(_lanScroll, GUILayout.Height(110));
            if (net.LanRooms.Count == 0)
            {
                GUILayout.Label(_scanningLan ? "Scanning LAN (UDP 7778)..." : "Click 'Scan LAN' to find rooms.", _labelStyle);
            }
            else
            {
                foreach (var kv in net.LanRooms)
                {
                    var room = kv.Value;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{room.RoomName} ({room.PlayerCount}/{room.MaxPlayers}) - {room.HostIp}:{room.Port}", _labelStyle);
                    if (GUILayout.Button("Join", GUILayout.Width(55)))
                    {
                        StopLanScanIfActive(net);
                        net.JoinRoom(room.HostIp, room.Port, _playerName);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
        }

        void DrawConnectedControls(P2PNetworkManager net)
        {
            if (net.IsHost)
            {
                GUILayout.Label($"Share IP with friends: {P2PNetworkManager.GetLocalIPAddress()}:{net.HostPort}", _labelStyle);
            }
            else
            {
                GUILayout.Label($"Ping: {net.PingMs} ms", _labelStyle);
            }

            GUILayout.Space(8);
            GUILayout.Label($"Players ({1 + net.Peers.Count}/{net.MaxPlayers}):", _headerStyle);
            GUILayout.Label($"- P{net.LocalPeerId} {net.LocalPlayerName} (You)", _labelStyle);

            foreach (var kv in net.Peers)
            {
                var p = kv.Value;
                GUILayout.Label($"- P{p.PeerId} {p.Name}", _labelStyle);
            }

            GUILayout.Space(12);
            if (GUILayout.Button("Disconnect", _buttonStyle, GUILayout.Height(32)))
            {
                net.Disconnect();
            }
        }

        void StopLanScanIfActive(P2PNetworkManager net)
        {
            if (_scanningLan)
            {
                _scanningLan = false;
                net.StopLanDiscovery();
            }
        }
    }
}
