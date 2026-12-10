import numpy as np
def horn(Q, P, iters=200):
    qc, pc = Q.mean(0), P.mean(0); M = (Q-qc).T @ (P-pc)  # M[a][b] = sum q_a p_b
    Sxx,Sxy,Sxz,Syx,Syy,Syz,Szx,Szy,Szz = M.ravel()
    N = np.array([[Sxx+Syy+Szz, Syz-Szy, Szx-Sxz, Sxy-Syx],
                  [Syz-Szy, Sxx-Syy-Szz, Sxy+Syx, Szx+Sxz],
                  [Szx-Sxz, Sxy+Syx, -Sxx+Syy-Szz, Syz+Szy],
                  [Sxy-Syx, Szx+Sxz, Syz+Szy, -Sxx-Syy+Szz]])
    shift = np.abs(N).sum(); v = np.array([1.0, 0, 0, 0])
    for _ in range(iters):
        v = (N + shift*np.eye(4)) @ v; v /= np.linalg.norm(v)
    w, x, y, z = v
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-w*z), 2*(x*z+w*y)], [2*(x*y+w*z), 1-2*(x*x+z*z), 2*(y*z-w*x)], [2*(x*z-w*y), 2*(y*z+w*x), 1-2*(x*x+y*y)]])
    return R, pc - R @ qc
def kabsch(Q, P):
    qc, pc = Q.mean(0), P.mean(0); Hm = (Q-qc).T @ (P-pc); U, S, Vt = np.linalg.svd(Hm)
    d = np.sign(np.linalg.det(Vt.T @ U.T)); R = Vt.T @ np.diag([1,1,d]) @ U.T; return R, pc - R @ qc
rng = np.random.default_rng(2); W,H,D = 0.246,0.372,0.433
Q = np.array([[0,0,0],[W,0,0],[0,H,0],[W,H,D]], float); worst = 0
for _ in range(500):
    q = rng.normal(size=4); q /= np.linalg.norm(q); w,x,y,z = q
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-w*z), 2*(x*z+w*y)], [2*(x*y+w*z), 1-2*(x*x+z*z), 2*(y*z-w*x)], [2*(x*z-w*y), 2*(y*z+w*x), 1-2*(x*x+y*y)]]); t = rng.uniform(-1,1,3)
    P = (R @ Q.T).T + t + rng.normal(0, 0.005, Q.shape)
    R1,t1 = horn(Q,P); R2,t2 = kabsch(Q,P); worst = max(worst, np.abs(R1-R2).max(), np.abs(t1-t2).max())
print("max |Horn(power iteration) - Kabsch(SVD)| over 500 random poses:", worst)
