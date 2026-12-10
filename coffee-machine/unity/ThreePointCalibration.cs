// Places the machine root on the real coffee machine from three touched points (predefined-position registration).
// Touch, with the right controller tip, in this order: front-bottom-left, front-bottom-right, front-top-left corner of the body.
// Works with any OpenXR controller through UnityEngine.XR (trigger = record point). NOT yet compiled/tested on device.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class ThreePointCalibration : MonoBehaviour
{
    public Transform controllerTip;      // a child of the right controller at the tip
    public Transform machineRoot;        // parent of all anchors (ProductPackageLoader spawns under it)
    public bool calibrated;
    readonly List<Vector3> pts = new List<Vector3>();
    bool wasPressed;

    void Update()
    {
        if (calibrated) return;
        var dev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        bool pressed = dev.TryGetFeatureValue(CommonUsages.triggerButton, out bool t) && t;
        if (pressed && !wasPressed) Record(controllerTip.position);
        wasPressed = pressed;
    }

    public void Record(Vector3 p)
    {
        pts.Add(p);
        if (pts.Count == 3) Solve(pts[0], pts[1], pts[2]);
    }

    // p0 = (0,0,0), p1 = (w,0,0), p2 = (0,h,0) in the product frame (front face); +z of the root points into the machine
    public void Solve(Vector3 p0, Vector3 p1, Vector3 p2)
    {
        Vector3 right = (p1 - p0).normalized;
        Vector3 up0 = (p2 - p0);
        Vector3 forward = Vector3.Cross(right, up0).normalized;   // away from the user, into the body
        Vector3 up = Vector3.Cross(forward, right).normalized;
        machineRoot.SetPositionAndRotation(p0, Quaternion.LookRotation(forward, up));
        calibrated = true;
        Debug.Log($"Calibrated: width {(p1 - p0).magnitude:F3} m, height {(p2 - p0).magnitude:F3} m (spec 0.246 / 0.372)");
    }

    public void ResetCalibration() { pts.Clear(); calibrated = false; }
}
