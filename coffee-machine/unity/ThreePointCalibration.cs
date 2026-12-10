// Places the machine root on the real coffee machine from touched body corners (predefined-position registration).
// Touch with the right controller tip, in this order (trigger = record):
//   1 front-bottom-left, 2 front-bottom-right, 3 front-top-left, 4 back-top-right (recommended), 5 front-top-right (optional)
// 3 points -> closed form; >= 4 points -> least squares (Horn's quaternion method, power iteration; matches Kabsch/SVD to 1e-8
// in tools test .work/horn_test.py). Simulated 5 mm touch noise: 3 pts mean 9.8 mm / 95% 21 mm, 4 pts mean 4.4 mm / 95% 8 mm.
// Unity frame of the root: x right, y up, +z into the machine; size from the manual spec 246 x 372 x 433 mm.
// NOT yet compiled/tested on device.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class ThreePointCalibration : MonoBehaviour
{
    public Transform controllerTip;      // child of the right controller at the tip
    public Transform machineRoot;        // parent of all anchors
    public int pointsToUse = 4;          // 3, 4 or 5
    public Vector3 bodySize = new Vector3(0.246f, 0.372f, 0.433f);
    public bool calibrated;
    readonly List<Vector3> touched = new List<Vector3>();
    bool wasPressed;

    Vector3[] Reference()
    {
        float w = bodySize.x, h = bodySize.y, d = bodySize.z;
        return new[] { new Vector3(0, 0, 0), new Vector3(w, 0, 0), new Vector3(0, h, 0), new Vector3(w, h, d), new Vector3(w, h, 0) };
    }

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
        touched.Add(p);
        if (touched.Count == Mathf.Clamp(pointsToUse, 3, 5)) Solve();
    }

    public void Solve()
    {
        var Q = Reference();
        if (touched.Count == 3) SolveThree(touched[0], touched[1], touched[2]);
        else SolveLeastSquares(Q, touched);
        calibrated = true;
    }

    void SolveThree(Vector3 p0, Vector3 p1, Vector3 p2)
    {
        Vector3 right = (p1 - p0).normalized;
        Vector3 forward = Vector3.Cross(right, p2 - p0).normalized;   // into the body
        Vector3 up = Vector3.Cross(forward, right).normalized;
        machineRoot.SetPositionAndRotation(p0, Quaternion.LookRotation(forward, up));
    }

    // Horn (1987): rotation = eigenvector of the largest eigenvalue of N (4x4), found by shifted power iteration
    void SolveLeastSquares(Vector3[] Qall, List<Vector3> P)
    {
        int n = P.Count;
        Vector3 qc = Vector3.zero, pc = Vector3.zero;
        for (int i = 0; i < n; i++) { qc += Qall[i]; pc += P[i]; }
        qc /= n; pc /= n;
        float Sxx = 0, Sxy = 0, Sxz = 0, Syx = 0, Syy = 0, Syz = 0, Szx = 0, Szy = 0, Szz = 0;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = Qall[i] - qc, b = P[i] - pc;
            Sxx += a.x * b.x; Sxy += a.x * b.y; Sxz += a.x * b.z;
            Syx += a.y * b.x; Syy += a.y * b.y; Syz += a.y * b.z;
            Szx += a.z * b.x; Szy += a.z * b.y; Szz += a.z * b.z;
        }
        double[,] N = {
            { Sxx + Syy + Szz, Syz - Szy, Szx - Sxz, Sxy - Syx },
            { Syz - Szy, Sxx - Syy - Szz, Sxy + Syx, Szx + Sxz },
            { Szx - Sxz, Sxy + Syx, -Sxx + Syy - Szz, Syz + Szy },
            { Sxy - Syx, Szx + Sxz, Syz + Szy, -Sxx - Syy + Szz } };
        double shift = 0;
        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) shift += System.Math.Abs(N[r, c]);
        double[] v = { 1, 0, 0, 0 };
        for (int it = 0; it < 200; it++)
        {
            var nv = new double[4];
            for (int r = 0; r < 4; r++) { nv[r] = shift * v[r]; for (int c = 0; c < 4; c++) nv[r] += N[r, c] * v[c]; }
            double len = System.Math.Sqrt(nv[0] * nv[0] + nv[1] * nv[1] + nv[2] * nv[2] + nv[3] * nv[3]);
            for (int r = 0; r < 4; r++) v[r] = nv[r] / len;
        }
        var q = new Quaternion((float)v[1], (float)v[2], (float)v[3], (float)v[0]);   // (x, y, z, w)
        machineRoot.SetPositionAndRotation(pc - q * qc, q);
        float rms = 0;
        for (int i = 0; i < n; i++) rms += (q * Qall[i] + (pc - q * qc) - P[i]).sqrMagnitude;
        Debug.Log($"Calibrated with {n} points, RMS residual {Mathf.Sqrt(rms / n) * 1000f:F1} mm");
    }

    public void ResetCalibration() { touched.Clear(); calibrated = false; }
}
