// Loads StreamingAssets/philips_espresso.json (tools/export_unity.py) and shows the current step's AR content
// at the 3D anchors under machineRoot. Next/previous step: right controller primary/secondary button.
// Content types: highlight (ring), arrow (direction vector), prohibition, timer, model3d (placeholder), text (head-locked panel).
// NOT yet compiled/tested on device; prefabs are simple placeholders to be replaced.
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.XR;

[System.Serializable] public class PkgAnchor { public string id, label, figureLabel; public float[] position, normal; public float confidence; }
[System.Serializable] public class PkgItem { public string type, anchor, text, image, model, relation; public float seconds; public float[] direction; }
[System.Serializable] public class PkgStep { public string id, section; public PkgItem[] items; }
[System.Serializable] public class PkgTask { public string id, name, goal; public PkgStep[] steps; }
[System.Serializable] public class Pkg { public string product; public float[] bodySize; public PkgAnchor[] anchors; public PkgTask[] tasks; }

public class ProductPackageLoader : MonoBehaviour
{
    public string fileName = "philips_espresso.json";
    public Transform machineRoot;
    public GameObject highlightPrefab, arrowPrefab, prohibitionPrefab, ghostPrefab;
    public TextMesh headPanel;           // replace with TextMeshPro in the project
    public string taskId = "aqua";

    Pkg pkg; PkgTask task; int stepIndex;
    readonly Dictionary<string, PkgAnchor> anchors = new Dictionary<string, PkgAnchor>();
    readonly List<GameObject> spawned = new List<GameObject>();
    bool prevA, prevB;

    void Start()
    {
        pkg = JsonUtility.FromJson<Pkg>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, fileName)));
        foreach (var a in pkg.anchors) anchors[a.id] = a;
        SelectTask(taskId);
    }

    public void SelectTask(string id)
    {
        task = System.Array.Find(pkg.tasks, t => t.id == id) ?? pkg.tasks[0];
        stepIndex = 0; Show();
    }

    static Vector3 V(float[] v) => v == null || v.Length < 3 ? Vector3.zero : new Vector3(v[0], v[1], v[2]);

    void Show()
    {
        foreach (var g in spawned) Destroy(g);
        spawned.Clear();
        var step = task.steps[stepIndex];
        var text = $"{task.name}  {stepIndex + 1}/{task.steps.Length}\n";
        foreach (var it in step.items)
        {
            if (it.type == "text") { text += it.text + "\n"; continue; }
            if (it.type == "confirm") { text += "✔ " + it.text + "\n"; continue; }
            if (it.type == "question") { text += "? " + it.text + "\n"; continue; }
            if (string.IsNullOrEmpty(it.anchor) || !anchors.TryGetValue(it.anchor, out var a)) continue;
            Vector3 p = machineRoot.TransformPoint(V(a.position));
            Vector3 n = machineRoot.TransformDirection(V(a.normal));
            GameObject g = null;
            switch (it.type)
            {
                case "highlight": g = Instantiate(highlightPrefab, p + n * 0.003f, Quaternion.LookRotation(-n)); break;
                case "prohibition": g = Instantiate(prohibitionPrefab, p + n * 0.005f, Quaternion.LookRotation(-n)); break;
                case "arrow":
                    Vector3 d = machineRoot.TransformDirection(V(it.direction)).normalized;
                    if (d == Vector3.zero) d = -n;
                    Vector3 start = Vector3.Dot(d, n) < 0 ? p + n * 0.09f : p + n * 0.01f;
                    g = Instantiate(arrowPrefab, start, Quaternion.LookRotation(d)); break;
                case "model3d": g = Instantiate(ghostPrefab, it.relation == "under" ? p + machineRoot.up * -0.07f + n * 0.04f : p, machineRoot.rotation); break;
                case "timer": text += $"⏱ {it.seconds} s\n"; break;
            }
            if (g != null) spawned.Add(g);
        }
        if (headPanel != null) headPanel.text = text;
    }

    void Update()
    {
        var dev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        bool a = dev.TryGetFeatureValue(CommonUsages.primaryButton, out bool pa) && pa;
        bool b = dev.TryGetFeatureValue(CommonUsages.secondaryButton, out bool pb) && pb;
        if (a && !prevA && stepIndex < task.steps.Length - 1) { stepIndex++; Show(); }
        if (b && !prevB && stepIndex > 0) { stepIndex--; Show(); }
        prevA = a; prevB = b;
    }
}
