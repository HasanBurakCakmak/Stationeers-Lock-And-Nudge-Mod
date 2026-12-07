using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine; 
using Assets.Scripts.Inventory; 
using Assets.Scripts.GridSystem; 
using Assets.Scripts.Util;
using Assets.Scripts;
using Assets.Scripts.Objects;
using System.Runtime.CompilerServices;



[BepInPlugin("com.LockAndNudge.mod", "Lock And Nudge Mod", "1.2")]

public class LockAndNudge : BaseUnityPlugin {
    // --- STATE VARIABLES ---
    public static bool IsLocked = false;
    public static bool AllowRedirect = false;
    public static Vector3 LockedPos;
    public static Vector3 InitialPos;
    public static Vector3 LockedForward;
    public static object LockedSupport;
    public static bool isFaceMount = false;

    // --- CONFIGURATION ENTRIES ---
    public static ConfigEntry<KeyCode> KeyLock;
    public static ConfigEntry<KeyCode> KeyForward;
    public static ConfigEntry<KeyCode> KeyBack;
    public static ConfigEntry<KeyCode> KeyLeft;
    public static ConfigEntry<KeyCode> KeyRight;
    public static ConfigEntry<KeyCode> KeyUp;
    public static ConfigEntry<KeyCode> KeyDown;
    public static ConfigEntry<KeyCode> VerticalModifier;
    public static ConfigEntry<float> MaxStepDistance;
    public static ConfigEntry<bool> UseItemGridSize;

    private void EndLock() {
        LockAndNudge.IsLocked = false;
        LockAndNudge.isFaceMount = false;
        LockAndNudge.LockedSupport = null;
        LockAndNudge.AllowRedirect = false;
    }

    private Vector3 GetDominantAxis(Vector3 dir) {
        dir.y = 0; 

        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.z)) {
            // X is dominant (East/West)
            return new Vector3(Mathf.Sign(dir.x), 0, 0); 
        } else {
            // Z is dominant (North/South)
            return new Vector3(0, 0, Mathf.Sign(dir.z));
        }
    }

    void Awake() {
        //nudge inputs intialize
        KeyLock     = Config.Bind("Controls", "ToggleLock", KeyCode.H, "Key to freeze the hologram");

        KeyForward  = Config.Bind("Controls", "NudgeForward", KeyCode.UpArrow, "Push hologram away");
        KeyBack     = Config.Bind("Controls", "NudgeBack", KeyCode.DownArrow, "Pull hologram closer");
        KeyLeft     = Config.Bind("Controls", "NudgeLeft", KeyCode.LeftArrow, "Slide hologram left");
        KeyRight    = Config.Bind("Controls", "NudgeRight", KeyCode.RightArrow, "Slide hologram right");
        KeyUp       = Config.Bind("Controls", "NudgeUp", KeyCode.UpArrow, "Lift hologram up");
        KeyDown     = Config.Bind("Controls", "NudgeDown", KeyCode.DownArrow, "Drop hologram down");
        VerticalModifier = Config.Bind("Controls", "VerticalModifier", KeyCode.LeftShift, "Modifier key for vertical nudging. Set to None if you want to nudge up/down without holding a modifier.");
        MaxStepDistance  = Config.Bind("Settings", "MaxNudgeDistance(Meters)", 3f, "Max distance nudge can reach. A frame is 2 meters for scale. 0 disables nudging. -1 removes distance limit.");
        UseItemGridSize = Config.Bind("Settings", "UseDynamicGrid", true, "If true nudge distance will change based on Item. If false, always uses 0.5 meter steps.(Disable if high grid needs small nudges.)");
        
        var harmony = new Harmony("com.LockAndNudge.mod");
        harmony.PatchAll();
    }
    
    void Update() {
        if (InventoryManager.ConstructionCursor == null) {
            if (IsLocked) {
                EndLock();
            }
            return; //Instantly out if not in placement mode
        }

        if (Input.GetKeyDown(KeyLock.Value)) {
            IsLocked = !IsLocked;
            if (IsLocked)
                {
                InitialPos = LockedPos;
                var cursor = InventoryManager.ConstructionCursor;
                isFaceMount = cursor.PlacementType == PlacementSnap.FaceMount;
                if (isFaceMount)
                {
                    LockedForward = cursor.ThingTransform.forward;
                    LockedSupport = CursorManager.CursorThing;   
                }
            }
            else
            {
                EndLock();
            }
        }
        //nudge mechanic is done here
        if (IsLocked) {
            float step = 0.5f; 
            if (UseItemGridSize.Value && InventoryManager.ConstructionCursor != null)
            {
                float currentGrid=InventoryManager.ConstructionCursor.GridSize;
                if(currentGrid > 0.01f)
                    step = currentGrid;
            }
            Transform cam = Camera.main.transform;
            Vector3 rawForward = cam.forward;
            Vector3 rawRight = cam.right;

            Vector3 forwardDir = GetDominantAxis(rawForward);
            Vector3 rightDir = GetDominantAxis(rawRight);

            Vector3 proposedPos = LockedPos;
            bool modifierOk = VerticalModifier.Value == KeyCode.None || Input.GetKey(VerticalModifier.Value);
            bool up   = modifierOk && Input.GetKeyDown(KeyUp.Value);
            bool down = modifierOk && Input.GetKeyDown(KeyDown.Value);

            if (up || down) {
                // vertical group
                if (up)   proposedPos += Vector3.up * step;
                if (down) proposedPos += Vector3.down * step;
            } else {
                // horizontal group
                if (Input.GetKeyDown(KeyForward.Value)) proposedPos += forwardDir * step;
                if (Input.GetKeyDown(KeyBack.Value))    proposedPos -= forwardDir * step;
                if (Input.GetKeyDown(KeyRight.Value))   proposedPos += rightDir * step;
                if (Input.GetKeyDown(KeyLeft.Value))    proposedPos -= rightDir * step;
            }
            if (Vector3.Distance(proposedPos, InitialPos) <= MaxStepDistance.Value || MaxStepDistance.Value < 0)
                LockedPos=proposedPos;
        }
    }
}

[HarmonyPatch(typeof(InventoryManager), "PlacementMode")]
public static class ScopePatch_Placement {
    private static Thing _original;
    private static bool _didOverride;

    static void Prefix() {
        // Set Allow Redirect if the caller is placement functions.
        LockAndNudge.AllowRedirect = true;

        var support = LockAndNudge.LockedSupport as Thing;
        if (LockAndNudge.IsLocked && LockAndNudge.isFaceMount && support != null) {
            _original = CursorManager.Instance.FoundThing;
            CursorManager.Instance.FoundThing = support;
            _didOverride = true;
        }
    }

    static void Postfix() {
        LockAndNudge.AllowRedirect = false;

        if (_didOverride) {
            CursorManager.Instance.FoundThing = _original;
            _original = null;
            _didOverride = false;
        }
    }
}

[HarmonyPatch(typeof(InputHelpers), "GetCameraForwardGrid")]
public static class CameraGridPatch {
        public static bool Prefix(ref Vector3 __result) {
        
        if (LockAndNudge.IsLocked && LockAndNudge.AllowRedirect) {
            __result = LockAndNudge.LockedPos;
            return false;
        }
        return true;
    }
    
    public static void Postfix(ref Vector3 __result) {
        if (!LockAndNudge.IsLocked && LockAndNudge.AllowRedirect) {
            LockAndNudge.LockedPos = __result;
        }
    }
}

[HarmonyPatch(typeof(ExtensionMethods), "RotateOnto",
    new[] { typeof(Transform), typeof(Vector3), typeof(Vector3), typeof(Vector3), typeof(float) })]
public static class LockedFacingPatch {

    static void Prefix(Transform transform, Vector3 forward, ref Vector3 target, ref Vector3 relativeTo) {
        if (!LockAndNudge.IsLocked || !LockAndNudge.AllowRedirect) return;

        var cursor = InventoryManager.ConstructionCursor;
        if (cursor == null || transform != cursor.ThingTransform) return;
        if (cursor.PlacementType != PlacementSnap.FaceMount) return;

        // Only the call that aligns the item's own forward (not the roll/up alignment)
        if (Vector3.Angle(forward, transform.forward) > 0.5f) return;

        target = LockAndNudge.LockedForward;
        // The 3-argument overload computed this from the old target
        relativeTo = Vector3.Cross(forward, target);
    }
}
