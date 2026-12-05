using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace YeepsMenu
{
    internal static class RemoteServer
    {
        const string Token = "";

        static int _port = 8734;
        static TcpListener _listener;
        static Thread _thread;
        static volatile bool _run;
        static byte[] _icon;
        static readonly ConcurrentQueue<Action> Queue = new ConcurrentQueue<Action>();

        public static string Address { get; private set; }

        public static void Start()
        {
            if (_run) return;
            _run = true;

            for (int i = 0; i < 6 && _listener == null; i++)
            {
                try { _listener = new TcpListener(IPAddress.Any, _port); _listener.Start(); }
                catch { _listener = null; _port++; }
            }

            if (_listener == null) { _run = false; MelonLoader.MelonLogger.Error("[remote] no port"); return; }

            Address = "http://" + LanIp() + ":" + _port + "/";
            MelonLoader.MelonLogger.Msg("[remote] " + Address);

            _thread = new Thread(Loop) { IsBackground = true, Name = "YeepsRemote" };
            _thread.Start();
            Post(() => Icon());
        }

        public static void Stop()
        {
            _run = false;
            try { _listener?.Stop(); } catch { }
            _listener = null;
        }

        public static void Drain()
        {
            for (int i = 0; i < 64 && Queue.TryDequeue(out var a); i++)
            {
                try { a(); }
                catch (Exception e) { MelonLoader.MelonLogger.Error("[remote] " + e.Message); }
            }
        }

        static string LanIp()
        {
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        var s = ua.Address.ToString();
                        if (!s.StartsWith("127.")) return s;
                    }
                }
            }
            catch { }
            return "quest-ip";
        }

        static void Loop()
        {
            while (_run)
            {
                TcpClient c;
                try { c = _listener.AcceptTcpClient(); }
                catch { if (!_run) return; continue; }

                try
                {
                    c.ReceiveTimeout = 4000;
                    using (var s = c.GetStream())
                    {
                        var target = ReadTarget(s);
                        if (target != null) Handle(s, target);
                    }
                }
                catch { }
                finally { try { c.Close(); } catch { } }
            }
        }

        static string ReadTarget(NetworkStream s)
        {
            var sb = new StringBuilder();
            var buf = new byte[1];
            int seen = 0;

            while (s.Read(buf, 0, 1) == 1)
            {
                char ch = (char)buf[0];
                if (ch == '\n')
                {
                    if (seen == 0) return null;
                    if (++seen >= 2) break;
                    continue;
                }
                if (ch == '\r') continue;
                seen = 1;
                if (sb.Length < 512) sb.Append(ch);
            }

            var t = sb.ToString();
            int sp = t.IndexOf(' ');
            if (sp < 0) return null;
            int sp2 = t.IndexOf(' ', sp + 1);
            return sp2 < 0 ? null : t.Substring(sp + 1, sp2 - sp - 1);
        }

        static void Handle(NetworkStream s, string target)
        {
            int qm = target.IndexOf('?');
            var path = qm < 0 ? target : target.Substring(0, qm);
            var args = qm < 0 ? new Dictionary<string, string>() : ParseQuery(target.Substring(qm + 1));

            if (path == "/" || path == "/index.html") { Respond(s, 200, "text/html; charset=utf-8", Page()); return; }
            if (path == "/dump") { Respond(s, 200, "text/plain; charset=utf-8", Dump.Text.Length == 0 ? "no dump yet" : Dump.Text); return; }
            if (path == "/manifest.json") { Respond(s, 200, "application/manifest+json", Manifest()); return; }
            if (path == "/icon.png") { Respond(s, 200, "image/png", Icon()); return; }
            if (path == "/sw.js") { Respond(s, 200, "text/javascript", Sw()); return; }

            if (!path.StartsWith("/api/")) { Respond(s, 404, "text/plain", "nope"); return; }

            if (Token.Length > 0 && (!args.TryGetValue("t", out var tk) || tk != Token))
            { Respond(s, 403, "text/plain", "bad token"); return; }

            if (path == "/api/state") { Respond(s, 200, "application/json", State()); return; }

            Dispatch(path, args);
            Respond(s, 200, "application/json", "{\"ok\":1}");
        }

        static void Dispatch(string path, Dictionary<string, string> a)
        {
            a.TryGetValue("v", out var v);
            bool on = v == "1" || v == "true";

            switch (path)
            {
                case "/api/fly":       Post(() => Features.SetFly(!Features.Fly)); break;
                case "/api/noclip":    Post(() => Features.SetNoclip(!Features.Noclip)); break;
                case "/api/esp":       Post(() => Features.Esp = !Features.Esp); break;
                case "/api/invisible": Post(() => Features.SetInvisible(!Features.Invisible)); break;
                case "/api/longarms":  Post(() => Features.ToggleLongArms()); break;
                case "/api/forceauth": Post(() => Features.ForceAuth()); break;
                case "/api/anticheat": Post(() => Features.BypassAntiCheat()); break;
                case "/api/unlockall": Post(() => Features.UnlockAll()); break;
                case "/api/dump":      Post(() => Dump.Run()); break;
                case "/api/coins-reset": Post(() => Features.ResetCoins()); break;
                case "/api/coinitem":  Post(() => Features.SpawnCoin()); break;
                case "/api/giftitem":  Post(() => Features.SpawnGift()); break;

                case "/api/set":
                    a.TryGetValue("k", out var k);
                    Post(() =>
                    {
                        switch (k)
                        {
                            case "fly":       Features.SetFly(on); break;
                            case "noclip":    Features.SetNoclip(on); break;
                            case "esp":       Features.Esp = on; break;
                            case "invisible": Features.SetInvisible(on); break;
                        }
                    });
                    break;

                case "/api/name":
                    a.TryGetValue("v", out var nm);
                    Post(() => Features.SetName(nm));
                    break;

                case "/api/search":
                    a.TryGetValue("v", out var sv);
                    Post(() => ItemSpawner.SetSearch(sv));
                    break;

                case "/api/cat":
                    a.TryGetValue("c", out var sc);
                    Post(() => ItemSpawner.SetCategory((int)Num(sc, 0)));
                    break;

                case "/api/speed":
                    a.TryGetValue("d", out var sd);
                    Post(() => Features.FlySpeed = Clamp(Features.FlySpeed + Num(sd, 2f), 2f, 40f));
                    break;

                case "/api/jump":
                    a.TryGetValue("d", out var jd);
                    Post(() => Features.JumpMult = Clamp(Features.JumpMult + Num(jd, 0.5f), 0.5f, 5f));
                    break;

                case "/api/coins":
                    a.TryGetValue("n", out var cn);
                    Post(() => Features.GiveCoins((int)Num(cn, 0)));
                    break;

                case "/api/beans":
                    a.TryGetValue("n", out var bn);
                    Post(() => Features.GiveBeans((int)Num(bn, 0)));
                    break;

                case "/api/page":
                    a.TryGetValue("d", out var pd);
                    Post(() => { if (Num(pd, 1) < 0) ItemSpawner.Prev(); else ItemSpawner.Next(); });
                    break;

                case "/api/item":
                    a.TryGetValue("slot", out var sl);
                    Post(() => ItemSpawner.SpawnAt((int)Num(sl, 0)));
                    break;
            }
        }

        static void Post(Action a) => Queue.Enqueue(a);
        static float Num(string s, float f) => float.TryParse(s, out var r) ? r : f;
        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        static Dictionary<string, string> ParseQuery(string q)
        {
            var d = new Dictionary<string, string>();
            foreach (var pair in q.Split('&'))
            {
                if (pair.Length == 0) continue;
                int eq = pair.IndexOf('=');
                if (eq < 0) d[Uri.UnescapeDataString(pair)] = "";
                else d[Uri.UnescapeDataString(pair.Substring(0, eq))] = Uri.UnescapeDataString(pair.Substring(eq + 1));
            }
            return d;
        }

        static string State()
        {
            var sb = new StringBuilder("{");
            sb.Append("\"fly\":").Append(Features.Fly ? 1 : 0).Append(',');
            sb.Append("\"noclip\":").Append(Features.Noclip ? 1 : 0).Append(',');
            sb.Append("\"esp\":").Append(Features.Esp ? 1 : 0).Append(',');
            sb.Append("\"invisible\":").Append(Features.Invisible ? 1 : 0).Append(',');
            sb.Append("\"longarms\":").Append(Features.LongArms ? 1 : 0).Append(',');
            sb.Append("\"speed\":").Append(Features.FlySpeed.ToString("0")).Append(',');
            sb.Append("\"jump\":").Append(Features.JumpMult.ToString("0.0")).Append(',');
            sb.Append("\"page\":").Append(ItemSpawner.Page).Append(',');
            sb.Append("\"pages\":").Append(ItemSpawner.PageCount).Append(',');
            sb.Append("\"coins\":").Append(Features.CoinBalance()).Append(',');
            sb.Append("\"slots\":[");

            for (int i = 0; i < 8; i++)
            {
                if (i > 0) sb.Append(',');
                var k = ItemSpawner.KeyAt(i);
                sb.Append(k == null ? "null" : "\"" + k.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"");
            }
            return sb.Append("]}").ToString();
        }

        static string Manifest()
        {
            var start = Token.Length > 0 ? "/?t=" + Token : "/";
            return "{\"name\":\"Yeeps Remote\",\"short_name\":\"Yeeps\",\"display\":\"standalone\"," +
                   "\"background_color\":\"#0b0e14\",\"theme_color\":\"#0b0e14\",\"start_url\":\"" + start + "\"," +
                   "\"icons\":[{\"src\":\"/icon.png\",\"sizes\":\"180x180\",\"type\":\"image/png\"}]}";
        }

        static byte[] Icon()
        {
            if (_icon != null) return _icon;
            const int S = 180;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x - S / 2f, dy = y - S / 2f;
                    bool ring = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 58f) < 13f;
                    px[y * S + x] = ring ? new Color32(46, 160, 67, 255) : new Color32(11, 14, 20, 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            _icon = tex.EncodeToPNG();
            return _icon;
        }

        static string Sw() => "const C='yr1';self.addEventListener('install',e=>self.skipWaiting());" +
            "self.addEventListener('activate',e=>self.clients.claim());" +
            "self.addEventListener('fetch',e=>{const u=new URL(e.request.url);if(u.pathname.startsWith('/api/'))return;" +
            "e.respondWith(caches.match(e.request).then(r=>r||fetch(e.request).then(n=>{const c=n.clone();" +
            "caches.open(C).then(k=>k.put(e.request,c));return n})))});";

        static void Respond(NetworkStream s, int code, string type, string body)
            => Respond(s, code, type, Encoding.UTF8.GetBytes(body));

        static void Respond(NetworkStream s, int code, string type, byte[] bytes)
        {
            var head = "HTTP/1.1 " + code + " X\r\nContent-Type: " + type +
                       "\r\nContent-Length: " + bytes.Length +
                       "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
            var hb = Encoding.ASCII.GetBytes(head);
            s.Write(hb, 0, hb.Length);
            s.Write(bytes, 0, bytes.Length);
            s.Flush();
        }

        static string Page() => @"<!DOCTYPE html><html><head>
<meta name=viewport content='width=device-width,initial-scale=1,viewport-fit=cover'>
<meta name=apple-mobile-web-app-capable content=yes>
<meta name=apple-mobile-web-app-title content=Yeeps>
<meta name=theme-color content='#0b0e14'>
<link rel=manifest href=/manifest.json>
<link rel=apple-touch-icon href=/icon.png>
<title>YEEPS</title><style>
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
body{margin:0;padding:14px 14px 40px;background:#0b0e14;color:#e6edf3;
font:16px/1.3 -apple-system,system-ui,sans-serif}
h1{font-size:15px;letter-spacing:.16em;color:#7d8590;margin:0 0 14px;font-weight:600}
h2{font-size:11px;letter-spacing:.14em;color:#57606a;margin:22px 0 8px;font-weight:600}
.g{display:grid;grid-template-columns:1fr 1fr;gap:9px}
.row{display:grid;grid-template-columns:1fr 1fr;gap:9px;margin-top:9px}
button{font:inherit;font-weight:600;color:#e6edf3;background:#161b22;
border:1px solid #262c36;border-radius:12px;padding:16px 8px;min-height:56px}
button:active{background:#21262d}
.on{background:#12351f;border-color:#2ea043;color:#7ee787}
.wide{grid-column:1/-1}
input{width:100%;font:inherit;color:#e6edf3;background:#161b22;border:1px solid #262c36;
border-radius:12px;padding:15px 12px}
#st{margin-top:26px;font-size:12px;color:#57606a;word-break:break-all}
</style></head><body>
<h1>YEEPS REMOTE</h1>
<h2>MOVEMENT</h2>
<div class=g>
<button id=fly>FLY</button><button id=noclip>NOCLIP</button>
<button onclick=""api('/api/speed?d=-2')"">SPEED &minus;</button>
<button onclick=""api('/api/speed?d=2')"">SPEED +</button>
<button onclick=""api('/api/jump?d=-0.5')"">JUMP &minus;</button>
<button onclick=""api('/api/jump?d=0.5')"">JUMP +</button>
</div>
<h2>PLAYER</h2>
<div class=g><button id=invisible class=wide>INVISIBLE</button><button id=esp class=wide>ESP</button></div>
<h2>ACCOUNT</h2>
<input id=nm placeholder='new username' autocomplete=off autocapitalize=off spellcheck=false>
<div class=g style='margin-top:9px'>
<button class=wide onclick=""rename()"">SET NAME</button>
<button class=wide id=longarms>LONG ARMS</button>
<button onclick=""api('/api/forceauth')"">FORCE AUTH</button>
<button onclick=""api('/api/anticheat')"">BYPASS AC</button>
<button class=wide onclick=""api('/api/unlockall')"">UNLOCK ALL</button>
</div>
<h2>COINS</h2>
<div class=g>
<button onclick=""api('/api/coins?n=500')"">+500</button>
<button onclick=""api('/api/coins?n=5000')"">+5K</button>
<button onclick=""api('/api/coins?n=50000')"">+50K</button>
<button onclick=""api('/api/coins-reset')"">RESET</button>
</div>
<h2>BEANS</h2>
<div class=g>
<button onclick=""api('/api/beans?n=500')"">+500</button>
<button onclick=""api('/api/beans?n=5000')"">+5K</button>
</div>
<h2>SPAWN</h2>
<input id=qs placeholder='search items' autocomplete=off autocapitalize=off spellcheck=false>
<div class=g style='margin-top:9px'>
<button onclick=""api('/api/coinitem')"">SPAWN COIN</button>
<button onclick=""api('/api/giftitem')"">SPAWN GIFT</button>
</div>
<div class=g style='margin-top:9px'>
<button onclick=""api('/api/cat?c=0')"">ALL</button>
<button onclick=""api('/api/cat?c=1')"">CURRENCY</button>
<button onclick=""api('/api/cat?c=2')"">BOMBS</button>
<button onclick=""api('/api/cat?c=3')"">MOBILITY</button>
<button onclick=""api('/api/cat?c=4')"">PETS</button>
<button onclick=""api('/api/cat?c=5')"">WORLD</button>
</div>
<div class=row>
<button onclick=""api('/api/page?d=-1')"">&larr; PAGE</button>
<button onclick=""api('/api/page?d=1')"">PAGE &rarr;</button>
</div>
<div class=g id=slots></div>
<h2>DEBUG</h2>
<div class=g>
<button onclick=""api('/api/dump')"">DUMP</button>
<a href=/dump target=_blank><button style='width:100%'>VIEW DUMP</button></a>
</div>
<div id=st>connecting&hellip;</div>
<script>
const T=new URLSearchParams(location.search).get('t')||'';
const q=p=>p+(p.includes('?')?'&':'?')+'t='+encodeURIComponent(T);
async function api(p){try{await fetch(q(p),{cache:'no-store'})}catch(e){}tick()}
function rename(){const v=nm.value.trim();if(v)api('/api/name?v='+encodeURIComponent(v))}
let qt;
qs.oninput=()=>{clearTimeout(qt);qt=setTimeout(()=>api('/api/search?v='+encodeURIComponent(qs.value)),250)};
function paint(s){
 fly.classList.toggle('on',!!s.fly); noclip.classList.toggle('on',!!s.noclip);
 esp.classList.toggle('on',!!s.esp); invisible.classList.toggle('on',!!s.invisible);
 longarms.classList.toggle('on',!!s.longarms);
 st.textContent='speed '+s.speed+'  jump '+s.jump+'  coins '+s.coins+'  page '+(s.page+1)+'/'+s.pages;
 const box=document.getElementById('slots');
 if(box.childElementCount!==8){box.innerHTML='';
  for(let i=0;i<8;i++){const b=document.createElement('button');
   b.onclick=()=>api('/api/item?slot='+i);box.appendChild(b)}}
 [...box.children].forEach((b,i)=>{b.textContent=s.slots[i]||'\u2014'});
}
async function tick(){try{const r=await fetch(q('/api/state'),{cache:'no-store'});paint(await r.json())}
 catch(e){st.textContent='offline'}}
fly.onclick=()=>api('/api/fly');noclip.onclick=()=>api('/api/noclip');
esp.onclick=()=>api('/api/esp');invisible.onclick=()=>api('/api/invisible');
longarms.onclick=()=>api('/api/longarms');
if('serviceWorker'in navigator)navigator.serviceWorker.register('/sw.js');
tick();setInterval(tick,700);
</script></body></html>";
    }
}
