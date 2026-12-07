using System.Net;
using System.Net.Sockets;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

public class NetworkConnectUI : MonoBehaviour
{
    public GameManager gm;
    public ushort port = 7777;
    string joinIP = "127.0.0.1";
    string myIP;

    void Start()
    {
        myIP = GetLocalIP();
    }

    void OnGUI()
    {
        if (gm != null && gm.IsStarted) return;   // 게임 시작하면 숨기기

        GUI.skin.button.fontSize = 22;
        GUI.skin.label.fontSize = 22;
        GUI.skin.textField.fontSize = 22;

        float scale = Screen.height / 720f;             // 화면 높이에 맞춰 크기 조절
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        float w = 380f, h = 340f;
        float sw = Screen.width / scale, sh = Screen.height / scale;
        GUILayout.BeginArea(new Rect((sw - w) / 2f, (sh - h) / 2f, w, h), GUI.skin.box);

        var nm = NetworkManager.Singleton;
        var transport = nm.GetComponent<UnityTransport>();

        if (!nm.IsClient && !nm.IsServer)
        {
            GUILayout.Label("SLIME PARTY");
            GUILayout.Space(10);

            if (GUILayout.Button("Host (방 만들기)", GUILayout.Height(45)))
            {
                transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
                nm.StartHost();
            }

            GUILayout.Space(10);
            GUILayout.Label("Host IP:");
            joinIP = GUILayout.TextField(joinIP, GUILayout.Height(35));

            if (GUILayout.Button("Join (들어가기)", GUILayout.Height(45)))
            {
                transport.SetConnectionData(joinIP, port);
                nm.StartClient();
            }

            GUILayout.Space(10);
            if (GUILayout.Button("혼자 하기", GUILayout.Height(40)))
                gm.StartGame();
        }
        else
        {
            if (nm.IsHost)
            {
                GUILayout.Label($"[HOST] 내 IP: {myIP}");
                int count = nm.ConnectedClientsIds.Count;
                GUILayout.Label($"접속 인원: {count} / 2");
                GUILayout.Label(count < 2 ? "상대를 기다리는 중..." : "곧 시작합니다!");
            }
            else
            {
                GUILayout.Label(nm.IsConnectedClient ? "[CLIENT] 연결됨!\n곧 시작합니다!" : "연결 중...");
            }

            GUILayout.Space(10);
            if (GUILayout.Button("나가기", GUILayout.Height(40)))
                nm.Shutdown();
        }

        GUILayout.EndArea();
    }

    string GetLocalIP()
    {
        foreach (var addr in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            if (addr.AddressFamily == AddressFamily.InterNetwork)
                return addr.ToString();
        return "알 수 없음";
    }
}