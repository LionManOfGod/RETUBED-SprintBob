using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;
using Footlong;
using ConfigPage = Footlong.VendOS.ConfiguR.ConfiguR;
using UnityEngine.UI;
using TMPro;

[BepInPlugin(Id, "Sprint Bob", "1.9.0")]
[HarmonyPatch(typeof(LocomotionController), "FixedUpdate")]
public sealed class SprintBob : BaseUnityPlugin
{
    const string Id = "local.retubed.sprintbob";
    static readonly Bob motion = new Bob();
    Harmony hooks;
    static InputDevice headset;
    static BepInEx.Logging.ManualLogSource log;

    sealed class Control
    {
        internal string label;
        internal int min, max, initial;
        internal float scale;
        internal ConfigEntry<float> setting;
        internal System.Func<float> get;
        internal System.Action<float> set;
        internal readonly System.Collections.Generic.List<Slider> rows = new System.Collections.Generic.List<Slider>();
    }
    readonly System.Collections.Generic.List<Control> controls = new System.Collections.Generic.List<Control>();
    float saveAt;
    bool syncing;
    static ConfigEntry<bool> on;
    static System.Action<bool> setSprinting;
    // Bobbing replaces sprinting with the stick. A top speed of 100% leaves nothing to
    // bob for, and RETUBED Co-op sets that in raids against strangers. Then the stick sprints.
    static bool Active => on != null && on.Value && motion.maximum > 1;

    void BindControl(string key, string label, int min, int max, int initial, string description,
                     System.Func<float> get, System.Action<float> set, float scale=1)
    {
        var setting = Config.Bind("Movement", key, initial/scale, new ConfigDescription(description,
            new AcceptableValueRange<float>(min/scale,max/scale)));
        set(Numbers.Finite(setting.Value) ? setting.Value*scale : initial);
        controls.Add(new Control { label=label, min=min, max=max, initial=initial, scale=scale,
            setting=setting, get=get, set=set });
    }

    float Setting(string name, float value, float min, float max, string description)
    {
        float result = Config.Bind("Movement", name, value, new ConfigDescription(description,
            new AcceptableValueRange<float>(min,max))).Value;
        return Numbers.Finite(result) ? result : value;
    }
    void Awake()
    {
        log = Logger;
        motion.ClearCalibration();
        on = Config.Bind("Movement", "On", true, "Bob to run faster. While this is on, the stick does not sprint. Off gives the game's own movement.");
        on.SettingChanged += (sender, change) => motion.Stop();
        setSprinting = (System.Action<bool>)System.Delegate.CreateDelegate(typeof(System.Action<bool>),
            AccessTools.PropertySetter(typeof(LocomotionController), nameof(LocomotionController.Sprinting)));
        motion.deadzone = Setting("Stick deadzone",.10f,0,.5f,"Ignore stick input up to this radius. Beyond it the stick selects direction only.");
        motion.halfRange = Setting("Height range",.08f,.03f,.25f,"Half of the largest stroke in metres that counts as a quick small bob. Bigger bobs earn the rest of the speed.");
        BindControl("Sensitivity percent","Bob sensitivity (%)",25,200,100,
            "How easily small bobs earn the full bob speed boost.",()=>motion.sensitivity,v=>motion.sensitivity=v);
        BindControl("Bob speed boost percent","Bob speed boost (%)",0,150,60,
            "The most that quick bobbing can add, as a percentage of sprint speed.",()=>motion.rhythmBoost,v=>motion.rhythmBoost=v);
        BindControl("Bob height boost percent","Bob height boost (%)",0,150,60,
            "The most that big, quick bobs can add on top, as a percentage of sprint speed.",()=>motion.heightBoost,v=>motion.heightBoost=v);
        BindControl("Maximum multiplier","Max speed (% of sprint)",100,300,175,
            "Speed ceiling relative to sprint. 1 disables the boost.",()=>motion.maximum*100,v=>motion.maximum=v/100,100);
        BindControl("Rise time ms","Speed rise (ms)",0,500,0,
            "Time to reach 95% of an increase. Zero follows a faster rhythm immediately.",()=>motion.riseMs,v=>motion.riseMs=v);
        BindControl("Slowdown ms","Slowdown (ms)",100,800,300,
            "Time to shed 95% of the difference after a slower pace is detected.",()=>motion.slowdownMs,v=>motion.slowdownMs=v);
        BindControl("Minimum bob distance","Min bob distance (mm)",5,60,20,
            "Minimum travel in either direction in mm, scaled to calibrated height.",()=>motion.minimumMm,v=>motion.minimumMm=v);
        BindControl("Top speed bob height","Top speed bob height (mm)",150,450,280,
            "Head travel from lowest to highest point needed for top speed, scaled to calibrated height. Smaller bobs earn less of the height boost.",()=>motion.fullMm,v=>motion.fullMm=v);
        ConfigPage.PortPagesRequested += AddSettings;
        hooks = new Harmony(Id);
        hooks.PatchAll(typeof(SprintBob).Assembly);
        Logger.LogInfo("Sprint Bob ready. Game height sync enabled. F8 overrides height.");
    }
    void AddSettings(ConfigPage page)
    {
        if (page.PortTabs.ContainsKey(Id)) return;
        page.PortAddPage(Id, "Sprint Bob");
        var power = page.PortAddRow(Id, page.PortTogglePrefab);
        power.SetValues("Sprint Bob, no stick sprint", "Off", "On", () => on.Value ? 1 : 0);
        power.OnChange.AddListener(value => on.Value = value);
        foreach (var control in controls) AddSlider(page,control);
        var reset = page.PortAddRow(Id, page.PortSettingButtonPrefab);
        reset.GetComponentInChildren<TMP_Text>(true).text = "Reset bob settings";
        reset.onClick.AddListener(() => {
            foreach (var control in controls) control.set(control.initial);
            Change();
        });
        Logger.LogInfo($"Sprint Bob settings page added with {controls.Count} sliders.");
    }

    void AddSlider(ConfigPage page, Control control)
    {
        var row = page.PortAddRow(Id, page.PortFreeSliderPrefab);
        var slider = row.GetComponentInChildren<Slider>(true);
        slider.wholeNumbers = true;
        row.RoundToInt = true;
        row.SetOptions(control.label, control.min, control.max, control.get);
        slider.SetValueWithoutNotify(slider.value == control.min ? control.max : control.min);
        slider.value = control.get();
        control.rows.RemoveAll(r => !r);
        control.rows.Add(slider);
        row.OnChange.AddListener(v => {
            if (syncing) return;
            control.set(v);
            Change();
        });
    }

    void Change()
    {
        motion.Stop();
        saveAt = Time.unscaledTime + .5f;
        syncing = true;
        try
        {
            foreach (var control in controls)
                foreach (var row in control.rows) if (row) row.value = control.get();
        }
        finally { syncing = false; }
    }

    void SaveChanges()
    {
        if (saveAt <= 0) return;
        saveAt = 0;
        foreach (var control in controls) control.setting.Value=control.get()/control.scale;
        if (!Config.SaveOnConfigSet) Config.Save();
        Logger.LogInfo("Saved Sprint Bob settings.");
    }

    [HarmonyPatch]
    static class HeightSync
    {
        static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(StartupOptions), "Continue");
            yield return AccessTools.Method(typeof(Footlong.VendOS.ConfiguR.ConfiguR), "CalibrateSeatedHeight");
        }
        static void Postfix()
        {
            var settings = Singleton<Footlong.Settings>.I;
            if (!settings) return;
            float height = settings.settings["calibratedHeight"].floatValue;
            motion.Calibrate(height, HeadY());
            log.LogInfo($"Game calibration = {height:F3} m, XR ready = {motion.Ready}");
        }
    }
    static float HeadY()
    {
        if (!headset.isValid) headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!headset.isValid ||
            (headset.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) ||
            !headset.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position)) return float.NaN;
        return position.y;
    }
    void Update()
    {
        if (saveAt > 0 && Time.unscaledTime >= saveAt) SaveChanges();
        if (UnityEngine.InputSystem.Keyboard.current?.f8Key.wasPressedThisFrame == true) motion.ClearCalibration();
        if (!Active) return;
        bool ready = motion.Ready;
        if (Time.timeScale<=0 || Time.unscaledTime-lastInput>.12f) motion.Stop();
        motion.Sample(HeadY(), Time.unscaledDeltaTime);
        LogDrop();
        if (!ready && motion.Ready) Logger.LogInfo($"Using height = {motion.Height:F3} m");
    }

    // Records why a fast run suddenly slowed down.
    static float peak, peakAt, nextDrop;
    static bool stick;
    static void LogDrop()
    {
        float now=Time.unscaledTime;
        if (motion.Boost>=peak || now-peakAt>.6f) { peak=motion.Boost; peakAt=now; return; }
        if (peak<2 || motion.Boost>peak*.5f || now<nextDrop) return;
        nextDrop=now+1;
        string why=now-lastInput>.12f ? "no stick reading" : !motor ? "jumping, climbing or movement off" :
            !stick ? "stick released" : motion.Ended;
        log.LogInfo($"Boost fell from {peak:F2} to {motion.Boost:F2} m/s: {why}. Last stroke {motion.LastStroke*1000:F0} mm, cycle {motion.LastPeriod:F2} s, grounded {motor && motor.IsGrounded}");
        peak=0;
    }

    // The click of the stick, hold or toggle.
    static bool StickSprint(bool pressed) => pressed && !Active;

    static Vector2 DirectionOnly(Vector2 axis)
    {
        if (!Active) return axis;
        motion.Direction(ref axis.x, ref axis.y);
        lastInput=Time.unscaledTime;
        stick=axis.sqrMagnitude>0;
        motion.SetMovement(motor && axis.sqrMagnitude>0,normalWalk,normalSprint,motor && motor.IsGrounded);
        return axis;
    }

    // Only normalize the locomotion read. Turning, UI and armswinger read elsewhere.
    [HarmonyTranspiler]
    static System.Collections.Generic.IEnumerable<CodeInstruction> NormalizeMoveStick(
        System.Collections.Generic.IEnumerable<CodeInstruction> instructions)
    {
        var read = AccessTools.Method(typeof(Footlong.Input), "GetAxis2D");
        var normalize = AccessTools.Method(typeof(SprintBob), nameof(DirectionOnly));
        var code = new System.Collections.Generic.List<CodeInstruction>(instructions);
        int index = code.FindIndex(op => op.Calls(read));
        if (index < 0 || index != code.FindLastIndex(op => op.Calls(read)))
        {
            log.LogWarning("Movement stick read changed. Keeping original analog input.");
            return code;
        }
        code.Insert(index + 1, new CodeInstruction(System.Reflection.Emit.OpCodes.Call, normalize));
        var filter = AccessTools.Method(typeof(SprintBob), nameof(StickSprint));
        int found = 0;
        for (int i = code.Count - 1; i >= 0; --i)
        {
            if (!(code[i].operand is System.Reflection.MethodInfo m) || m.DeclaringType != typeof(Footlong.Input) ||
                m.Name != "GetButton" && m.Name != "GetButtonDown") continue;
            code.Insert(i + 1, new CodeInstruction(System.Reflection.Emit.OpCodes.Call, filter));
            found++;
        }
        if (found != 2) log.LogWarning($"Sprint button read changed ({found}). The stick may still sprint.");
        return code;
    }

    static RaycastCharacterController motor;
    static float normalWalk, normalSprint, lastInput, nextLog;
    struct Original { public bool changed; public float walk, sprint; }
    [HarmonyPrefix]
    static void Before(LocomotionController __instance, RaycastCharacterController ___cc, out Original __state)
    {
        __state = default;
        motor = null;
        // Also ends a sprint that was on when this was turned on.
        if (Active && LocomotionController.Sprinting) setSprinting(false);
        if (!Active || !__instance.smoothMoveEnabled || __instance.smoothMoveMode != LocomotionController.SmoothMoveMode.Stick ||
            __instance.disableAllMovement || !___cc || ___cc.noclip || ___cc.IsJumping || ___cc.isClimbing) { motion.Stop(); return; }
        motor = ___cc;
        normalWalk = __instance.walkSpeed;
        normalSprint = __instance.sprintSpeed;
        if (!___cc.IsGrounded || motion.Boost <= 0) return;
        __state = new Original { changed=true, walk=__instance.walkSpeed, sprint=__instance.sprintSpeed };
        __instance.walkSpeed = motion.Target(__state.walk, __state.sprint);
        __instance.sprintSpeed = motion.Target(__state.sprint, __state.sprint);
    }
    [HarmonyFinalizer]
    static void Restore(LocomotionController __instance, Original __state)
    {
        if (!__state.changed) return;
        __instance.walkSpeed = __state.walk;
        __instance.sprintSpeed = __state.sprint;
    }
    // The motor consumes the target in a separate physics callback. Leave
    // collisions, slopes, head displacement and time scaling to the game.
    [HarmonyPatch(typeof(RaycastCharacterController), nameof(RaycastCharacterController.UpdateVelocity))]
    static class GroundResponse
    {
        struct Saved { public bool active; public float acceleration; }
        static void Prefix(RaycastCharacterController __instance, ref float ___groundedAcceleration,
                           Vector3 ___moveVector, ref Vector3 __0, float __1, out Saved __state)
        {
            __state = default;
            if (!ReferenceEquals(__instance, motor) || !__instance.IsGrounded || __instance.IsJumping ||
                __instance.noclip || __instance.isClimbing) return;
            Vector3 velocity = __0 - __instance.HeadVelocity;
            float speed = Horizontal(velocity);
            float target = Horizontal(___moveVector);
            // Let the motor track the new speed in one tick when moving straight.
            // Preserve normal steering, braking on stick release, and collision handling.
            float extra = 0;
            if (speed > normalSprint && target <= .01f) extra = 12f;
            else if (target > .01f && motion.Boost > 0 &&
                     normalSprint > 0 && __1 > 0 && __instance.LocomotionTimescaleFactor == 1f &&
                     (velocity.x*___moveVector.x + velocity.z*___moveVector.z) > .98f*speed*target)
                extra = System.Math.Min(System.Math.Abs(target-speed),normalSprint*motion.maximum-normalWalk) / __1;
            if (extra <= 0 || ___groundedAcceleration <= 0) return;
            __state = new Saved { active=true, acceleration=___groundedAcceleration };
            ___groundedAcceleration += extra;
        }
        static float Horizontal(Vector3 v) => Mathf.Sqrt(v.x*v.x + v.z*v.z);
        static void Finalizer(RaycastCharacterController __instance, ref float ___groundedAcceleration,
                              Vector3 ___moveVector, ref Vector3 __0, Saved __state)
        {
            if (__state.active) ___groundedAcceleration = __state.acceleration;
            if (!ReferenceEquals(__instance, motor)) return;
            if (Time.unscaledTime < nextLog || Horizontal(___moveVector) < .01f) return;
            nextLog = Time.unscaledTime + 3f;
            float speed = Horizontal(__0 - __instance.HeadVelocity);
            log.LogInfo($"Bob +{motion.Boost:F2} m/s, beats {motion.Beats}, last stroke {motion.LastStroke*1000:F0} mm, cycle {motion.LastPeriod:F2} s, grounded {__instance.IsGrounded}, target {Horizontal(___moveVector):F2} m/s, motor {speed:F2} m/s, normal sprint {normalSprint:F2} m/s");
        }
    }
    void OnDestroy()
    {
        ConfigPage.PortPagesRequested -= AddSettings;
        motor = null;
        hooks?.UnpatchSelf();
        SaveChanges();
    }
}
