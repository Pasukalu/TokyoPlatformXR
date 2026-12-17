// Minimal host for the production controller. Nothing here is imported into Unity.
using System;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

namespace UnityEngine
{
    public class HeaderAttribute(string label) : Attribute { public string Label = label; }
    public class GameObject { public void SetActive(bool on) {} }
    public class Light {}
    public class Material {}
    public static class Mathf { public static float Max(float a, float b) => Math.Max(a, b); }
}

namespace VRC.Udon.Common { public struct SerializationResult { public bool success; } }
namespace VRC.Udon.Common.Interfaces { public enum NetworkEventTarget { Owner } }
namespace VRC.SDKBase
{
    public class VRCPlayerApi {}
    public static class Networking
    {
        public static GameObject Owner;
        public static bool IsOwner(GameObject obj) => Owner == obj;
        public static double Now;
        public static double GetServerTimeInSeconds() => Now;
        public static double CalculateServerDeltaTime(double a, double b) =>
            Math.IEEERemainder(a - b, 4294967.296); // signed 32-bit millisecond clock
    }
}

namespace UdonSharp
{
    public enum BehaviourSyncMode { Manual }
    public class UdonBehaviourSyncModeAttribute(BehaviourSyncMode mode) : Attribute { public BehaviourSyncMode Mode = mode; }
    public class UdonSyncedAttribute : Attribute {}
    public class UdonSharpBehaviour
    {
        public GameObject gameObject = new();
        public int Sends;
        public string Request;
        public void RequestSerialization() => Sends++;
        public void SendCustomNetworkEvent(NetworkEventTarget target, string name) => Request = name;
        public void SendCustomEventDelayedSeconds(string name, float delay) {}
        public virtual void OnDeserialization() {}
        public virtual void OnPostSerialization(SerializationResult result) {}
        public virtual void OnOwnershipTransferred(VRCPlayerApi player) {}
        public virtual void OnPlayerLeft(VRCPlayerApi player) {}
    }
}

namespace TokyoPlatform.Udon
{
    public class PersonalMenuController
    {
        public string Sounds = "";
        public void PlayGroupPhotoCue(bool shutter) => Sounds += shutter ? "S" : ".";
        public void RefreshCurrentPage() {}
    }
    public class SpawnRecoveryController { public void EnsureLocalPlayerSafeAfterEraSwitch(int era) {} }
    public class StationSeatController { public void ForceSafeExitLocalPlayer() {} public void SetLocalSeatInteractionEnabled(bool on) {} }
    public class VendingMachineController { public void OnEraLeaving2026() {} }
    public class StationItemRegistry { public void OnLeavingEra(int era) {} }
    public class StationTerminalController { public void RefreshDisplay() {} }
    public class PerformanceController { public void ReapplyLocalQualityAfterEraSwitch() {} }
    public class LocalAudioSettings { public void PlayEraChime() {} }
    public class CinematicTimelineStub
    {
        public void OnEraTransitionStarted(int from, int to, double start, float length) {}
        public void OnEraMidpointSwapped(int era) {}
        public void OnEraTransitionCompleted(int era) {}
    }
    public class StationEnvironmentController { public void RefreshAtmosphere() {} }
}
