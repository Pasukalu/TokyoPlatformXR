// From repository root: dotnet run --project tools/vrc-photo-test
// Tests the actual C# state machine, not Udon bytecode or real client transport.
using System;
using System.Reflection;
using TokyoPlatform.Udon;
using UdonSharp;
using VRC.SDKBase;

static TokyoEraController Client() => new() { personalMenuController = new() };

static void Receive(TokyoEraController from, TokyoEraController to, double at)
{
    Networking.Now = at;
    foreach (var field in typeof(TokyoEraController).GetFields())
        if (field.IsDefined(typeof(UdonSyncedAttribute))) field.SetValue(to, field.GetValue(from));
    to.OnDeserialization();
}

static void Frame(TokyoEraController client, double at, string expected)
{
    Networking.Now = at;
    typeof(TokyoEraController).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(client, null);
    var actual = client.personalMenuController.Sounds;
    if (actual != expected) throw new Exception($"At {at}: expected '{expected}', heard '{actual}'");
}

var owner = Client();
var guest = Client();
Networking.Owner = owner.gameObject;
Receive(owner, guest, 99);
Frame(guest, 99.5, "");
Networking.Now = 100;
guest.RequestGroupPhotoCountdown();
if (guest.Sends != 0 || guest.Request != nameof(owner.NetRequestGroupPhotoCountdown))
    throw new Exception("A guest must forward to the owner");
owner.NetRequestGroupPhotoCountdown();
owner.RequestGroupPhotoCountdown();
owner.NetRequestGroupPhotoCountdown();
if (owner.Sends != 1) throw new Exception("Repeated requests restarted the timer");

// A packet delayed 350 ms, a second guest joining mid-countdown, and a frozen frame.
var mid = Client();
var stalled = Client();
Receive(owner, stalled, 100.25);
Receive(owner, guest, 100.35);
foreach (var c in new[] { owner, guest })
{
    Frame(c, 100.49, "");
    Frame(c, 100.50, ".");
}
Receive(owner, guest, 100.51);
Frame(guest, 100.52, ".");
guest.Request = null;
guest.RequestGroupPhotoCountdown();
if (guest.Request != null) throw new Exception("An active guest queued another request");
Frame(owner, 101.51, "..");
Frame(guest, 101.52, "..");
Receive(owner, mid, 101.92);
Frame(mid, 101.92, "");

// The new owner inherits the lock. A slow frame plays only one current cue.
Networking.Owner = mid.gameObject;
Networking.Now = 102;
mid.OnOwnershipTransferred(new VRCPlayerApi());
mid.RequestGroupPhotoCountdown();
if (mid.Sends != 0) throw new Exception("Owner transfer lost the lock");
Frame(owner, 102.50, "...");
Frame(guest, 102.51, "...");
Frame(mid, 102.54, ".");
Frame(stalled, 102.56, ".");
Frame(stalled, 102.58, ".");
Frame(owner, 103.50, "...S");
Frame(guest, 103.51, "...S");
Frame(mid, 103.52, ".S");
Frame(guest, 103.55, "...S");
Frame(stalled, 120.0, ".");

// No backfill on join, even inside the frame tolerance following the shutter.
foreach (double t in new[] { 103.51, 3600.0 })
{
    var late = Client();
    Receive(owner, late, t);
    Frame(late, t, "");
    Frame(late, t + 3, "");
}

// The next round works. An older snapshot cannot reset a client, even on handoff.
Networking.Now = 104;
mid.RequestGroupPhotoCountdown();
if (mid.Sends != 1) throw new Exception("Next countdown blocked");
Receive(mid, guest, 104.20);
Receive(owner, guest, 104.30);
Frame(guest, 104.51, "...S.");
Networking.Owner = guest.gameObject;
guest.OnOwnershipTransferred(new VRCPlayerApi());
if (guest.syncedPhotoCountdownSeq != mid.syncedPhotoCountdownSeq ||
    guest.syncedPhotoRequestTime != mid.syncedPhotoRequestTime)
    throw new Exception("New owner lost the live countdown");
int beforeClick = guest.Sends;
guest.RequestGroupPhotoCountdown();
if (guest.Sends != beforeClick) throw new Exception("Stale packet unlocked an active countdown");
Frame(guest, 107.53, "...S.S");

// A server clock wrap between the first two ticks must not freeze or restart it.
var wrap = Client();
Networking.Owner = wrap.gameObject;
Networking.Now = 2147483.0;
wrap.RequestGroupPhotoCountdown();
Frame(wrap, 2147483.51, ".");
Frame(wrap, 2147484.51 - 4294967.296, "..");
wrap.RequestGroupPhotoCountdown();
if (wrap.Sends != 1) throw new Exception("Clock wrap lost the lock");
Frame(wrap, 2147485.51 - 4294967.296, "...");
Frame(wrap, 2147486.51 - 4294967.296, "...S");
Console.WriteLine("PASS: routing, duplicate requests, latency, late join, stalls, ownership, stale packets, clock wrap");
