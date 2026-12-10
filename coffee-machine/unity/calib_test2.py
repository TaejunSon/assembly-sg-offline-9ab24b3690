import json, numpy as np
pk = json.load(open('unity/StreamingAssets/philips_espresso.json', encoding='utf-8'))
W, H, D = pk['bodySize']; A = np.array([a['position'] for a in pk['anchors']])
SETS = {"3pt front (FBL,FBR,FTL)": [[0,0,0],[W,0,0],[0,H,0]],
        "4pt + back-top-right": [[0,0,0],[W,0,0],[0,H,0],[W,H,D]],
        "5pt + front-top-right": [[0,0,0],[W,0,0],[0,H,0],[W,H,D],[W,H,0]]}
def kabsch(Q, P):  # find R,t with P ~ R Q + t
    qc, pc = Q.mean(0), P.mean(0); Hm = (Q-qc).T @ (P-pc); U, S, Vt = np.linalg.svd(Hm)
    d = np.sign(np.linalg.det(Vt.T @ U.T)); R = Vt.T @ np.diag([1,1,d]) @ U.T; return R, pc - R @ qc
def three(Q, P):
    p0, p1, p2 = P[:3]; r = (p1-p0)/np.linalg.norm(p1-p0); f = np.cross(r, p2-p0); f/=np.linalg.norm(f); u = np.cross(f, r)
    return np.column_stack([r,u,f]), p0
rng = np.random.default_rng(1)
for name, pts in SETS.items():
    Q = np.array(pts, float); e_all = []
    for _ in range(400):
        c, s = np.cos(th:=rng.uniform(-np.pi,np.pi)), np.sin(th); R = np.array([[c,0,s],[0,1,0],[-s,0,c]]); t = rng.uniform(-1,1,3)
        P = (R @ Q.T).T + t + rng.normal(0, 0.005, Q.shape)
        Re, te = three(Q, P) if len(Q) == 3 else kabsch(Q, P)
        e_all.append(np.linalg.norm((Re @ A.T).T + te - ((R @ A.T).T + t), axis=1))
    e = np.concatenate(e_all)*1000
    print("%-26s touch noise 5 mm -> anchor error mean %.1f mm, 95%% %.1f mm, max %.1f mm" % (name, e.mean(), np.percentile(e,95), e.max()))
