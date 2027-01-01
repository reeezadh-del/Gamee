using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

// Serverless multiplayer for phones on the same Wi-Fi or hotspot (UDP).
public class Lan : IDisposable
{
    const int Port = 47777;
    class Peer { public Transform avatar; public Vector3 pos; public float yaw, seen; public int car = -1; public IPAddress address; }

    readonly Dictionary<string, Peer> peers = new Dictionary<string, Peer>();
    readonly string id = Guid.NewGuid().ToString("N").Substring(0, 8);
    readonly List<IPAddress> broadcasts = new List<IPAddress>();
    UdpClient udp;
    float nextSend;

    public int Count { get { return peers.Count; } }
    public IEnumerable<Vector3> Positions { get { foreach (var p in peers.Values) yield return p.pos; } }

    public bool Occupied(int car)
    {
        foreach (var p in peers.Values) if (p.car == car) return true;
        return false;
    }

    public Lan()
    {
        try
        {
            udp = new UdpClient();
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
            udp.EnableBroadcast = true;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); udp = null; }
        FindBroadcasts();
    }

    void FindBroadcasts()
    {
        broadcasts.Add(IPAddress.Broadcast);
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                foreach (var a in n.GetIPProperties().UnicastAddresses)
                {
                    if (a.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(a.Address)) continue;
                    var b = a.Address.GetAddressBytes();
                    b[3] = 255;   // assumes a /24 network, the usual case for Wi-Fi and hotspots
                    broadcasts.Add(new IPAddress(b));
                }
        }
        catch (Exception e) { Debug.LogWarning(e.Message); }
    }

    void Send(byte[] data, IPAddress to)
    {
        try { udp.Send(data, data.Length, new IPEndPoint(to, Port)); }
        catch (SocketException) { }
    }

    public void Tick(Game game, Vector3 pos, float yaw, int car)
    {
        if (udp == null) return;
        var ci = CultureInfo.InvariantCulture;
        float now = Time.unscaledTime;

        if (now >= nextSend)
        {
            nextSend = now + 0.08f;
            var msg = string.Join("|", new[] { "JB2", id, pos.x.ToString("F2", ci), pos.y.ToString("F2", ci), pos.z.ToString("F2", ci), yaw.ToString("F0", ci), car.ToString(ci) });
            var data = Encoding.ASCII.GetBytes(msg);
            foreach (var b in broadcasts) Send(data, b);
            foreach (var p in peers.Values) Send(data, p.address);
        }

        while (udp.Available > 0)
        {
            var from = new IPEndPoint(IPAddress.Any, 0);
            string[] m;
            try { m = Encoding.ASCII.GetString(udp.Receive(ref from)).Split('|'); }
            catch (SocketException) { break; }
            float x, y, z, r;
            int c;
            if (m.Length != 7 || m[0] != "JB2" || m[1] == id) continue;
            if (!float.TryParse(m[2], NumberStyles.Float, ci, out x) || !float.TryParse(m[3], NumberStyles.Float, ci, out y)
                || !float.TryParse(m[4], NumberStyles.Float, ci, out z) || !float.TryParse(m[5], NumberStyles.Float, ci, out r)
                || !int.TryParse(m[6], NumberStyles.Integer, ci, out c)) continue;
            if (!(Mathf.Abs(x) < 500f && Mathf.Abs(y) < 500f && Mathf.Abs(z) < 500f && Mathf.Abs(r) <= 361f)) continue;
            Peer peer;
            if (!peers.TryGetValue(m[1], out peer))
            {
                if (peers.Count >= 7) continue;
                peer = new Peer { avatar = game.BuildPerson("Remote", new Color(0.85f, 0.65f, 0.1f), new Vector3(x, y, z)) };
                peers[m[1]] = peer;
            }
            peer.pos = new Vector3(x, y, z); peer.yaw = r; peer.seen = now; peer.address = from.Address;
            peer.car = c;
            if (c >= 0 && c == car && string.CompareOrdinal(id, m[1]) > 0) game.LeaveCar(c);
        }

        var gone = new List<string>();
        foreach (var kv in peers)
        {
            var p = kv.Value;
            p.avatar.gameObject.SetActive(p.car < 0);
            if (p.car >= 0) game.SyncCar(p.car, p.pos, p.yaw);
            p.avatar.position = Vector3.Lerp(p.avatar.position, p.pos, 12f * Time.deltaTime);
            p.avatar.rotation = Quaternion.Slerp(p.avatar.rotation, Quaternion.Euler(0, p.yaw, 0), 12f * Time.deltaTime);
            if (now - p.seen > 5f) gone.Add(kv.Key);
        }
        foreach (var k in gone) { UnityEngine.Object.Destroy(peers[k].avatar.gameObject); peers.Remove(k); }
    }

    public void Dispose() { if (udp != null) udp.Close(); udp = null; }
}
