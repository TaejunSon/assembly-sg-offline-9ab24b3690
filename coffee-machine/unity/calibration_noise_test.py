# Same math as ThreePointCalibration.Solve (Unity frame: product (x,y,z)->(x,y,-z)), random machine poses + touch noise
import json, numpy as np
pk = json.load(open('unity/StreamingAssets/philips_espresso.json', encoding='utf-8'))
W, H, D = pk['bodySize']
A = np.array([a['position'] for a in pk['anchors']])
rng = np.random.default_rng(0)
def rot(yaw):
    c, s = np.cos(yaw), np.sin(yaw); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
errs = {0.0: [], 0.005: [], 0.01: []}
for trial in range(300):
    R = rot(rng.uniform(-np.pi, np.pi)); t = rng.uniform(-1, 1, 3)
    world = lambda p: R @ p + t
    true = np.array([world(a) for a in A])
    for sd in errs:
        p0, p1, p2 = (world(np.array(q, float)) + rng.normal(0, sd, 3) for q in ([0, 0, 0], [W, 0, 0], [0, H, 0]))
        right = (p1 - p0) / np.linalg.norm(p1 - p0)
        fwd = np.cross(right, p2 - p0); fwd /= np.linalg.norm(fwd)
        up = np.cross(fwd, right)
        # Unity Cross is the same component formula; Unity is left-handed, so the right-handed check uses -fwd consistently
        Rm = np.column_stack([right, up, fwd])
        est = np.array([Rm @ a + p0 for a in A])
        errs[sd].append(np.linalg.norm(est - true, axis=1))
for sd, e in errs.items():
    e = np.concatenate(e); print("touch noise %.0f mm -> anchor error mean %.1f mm, 95%% %.1f mm, max %.1f mm" % (sd*1000, e.mean()*1000, np.percentile(e,95)*1000, e.max()*1000))
