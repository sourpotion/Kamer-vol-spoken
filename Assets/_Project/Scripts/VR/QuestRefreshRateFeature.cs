using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

#if UNITY_EDITOR
[UnityEditor.XR.OpenXR.Features.OpenXRFeature(
    UiName = "Prototype display refresh rate", Company = "VR Prototype",
    Desc = "Requests the preferred supported headset refresh rate when a session starts.",
    BuildTargetGroups = new[] { UnityEditor.BuildTargetGroup.Android },
    OpenxrExtensionStrings = "XR_FB_display_refresh_rate", Version = "1.0.0",
    FeatureId = "vrprototype.display-refresh-rate")]
#endif
public sealed class QuestRefreshRateFeature : OpenXRFeature
{
    [SerializeField, Min(0)] float preferredHz = 90;
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int GetProc(ulong instance, [MarshalAs(UnmanagedType.LPStr)] string name, out IntPtr function);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int RequestRate(ulong session, float rate);

    RequestRate request;
    protected override bool OnInstanceCreate(ulong instance)
    {
        if (OpenXRRuntime.IsExtensionEnabled("XR_FB_display_refresh_rate") && xrGetInstanceProcAddr != IntPtr.Zero)
        {
            var resolve = Marshal.GetDelegateForFunctionPointer<GetProc>(xrGetInstanceProcAddr);
            if (resolve(instance, "xrRequestDisplayRefreshRateFB", out var pointer) == 0 && pointer != IntPtr.Zero)
                request = Marshal.GetDelegateForFunctionPointer<RequestRate>(pointer);
        }
        return true;
    }
    protected override void OnSessionBegin(ulong session)
    {
        if (preferredHz > 0 && request != null && request(session, preferredHz) != 0)
            Debug.Log("Using the headset's runtime-selected refresh rate.");
    }
    protected override void OnInstanceDestroy(ulong instance) => request = null;
}