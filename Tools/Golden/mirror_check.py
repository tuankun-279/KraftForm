# Python mirror of the C# port (same control flow) to check the logic against the golden vectors before Unity compiles it.
import json, math, sys
M=0xffffffff
def i32(x): x&=M; return x-(1<<32) if x&0x80000000 else x
class Mul:
    def __init__(s,seed): s.a=i32(seed)
    def nu(s):
        s.a=i32(s.a+0x6D2B79F5); a=s.a
        t=i32((a^ ((a&M)>>15)) * (1|a))
        t=i32(i32(t+i32((t^((t&M)>>7))*(61|t)))^t)
        return (t^((t&M)>>14))&M
    def nx(s): return s.nu()/4294967296.0
    def ni(s,n): return math.floor(s.nx()*n)
def hash2(a,b):
    h=(i32(a)^i32(0x9e3779b9))&M
    h=((i32(h)^i32(b+0x7f4a7c15))&M)*0x85ebca6b&M
    h^=h>>13; h=h*0xc2b2ae35&M; return (h^(h>>16))&M
RAW=[["XXX"],["X","X","X"],["XXXX"],["X","X","X","X"],["XXXXX"],["X","X","X","X","X"],["XX","XX"],["XX","X."],["XX",".X"],["X.","XX"],[".X","XX"],["XXX","X.."],["XXX","..X"],["X..","XXX"],["..X","XXX"],["XX","X.","X."],["XX",".X",".X"],["X.","X.","XX"],[".X",".X","XX"],["XXX",".X."],[".X.","XXX"],["X.","XX","X."],[".X","XX",".X"],["XX.",".XX"],[".XX","XX."],["X.","XX",".X"],[".X","XX","X."],["XXX","XX."],["XX","XX","X."],["X.X","XXX"],["XXX","X.X"],[".X.","XXX",".X."],["X..","XXX","..X"]]
SH=[]
for r in RAW:
    cells=[(y,x) for y,row in enumerate(r) for x,ch in enumerate(row) if ch=="X"]
    SH.append((len(r),len(r[0]),cells))
TIERS=[(6,[2,2,3],[1,1,1],[99,99,99]),(6,[2,3,4],[1,1,1],[99,12,8]),(6,[2,3,5],[1,1,1],[99,8,3]),(6,[2,4,5],[1,1,1],[99,4,2]),(7,[3,4,5],[1,1,1],[99,2,1]),(7,[3,4,5],[1,1,1],[4,1,1])]
REG=[(0,0,4,4),(0,5,4,5),(5,0,5,10)]
def tierFor(base,idx,b=0):
    t=base-(1 if b==0 else 0)+idx//7; return max(0,min(5,t))
def shuffle(a,rng):
    for i in range(len(a)-1,0,-1):
        j=rng.ni(i+1); a[i],a[j]=a[j],a[i]
def assemble(sis,h,w,rng):
    pr=[0]*len(sis); pc=[0]*len(sis)
    for att in range(60):
        cells=[]; cs=set(); ok=True
        for k,si in enumerate(sis):
            H,W,sc=SH[si]; opts=[]
            for r0 in range(h-H+1):
                for c0 in range(w-W+1):
                    keys=[(r0+y)*100+(c0+x) for y,x in sc]
                    if any(q in cs for q in keys): continue
                    if k>0 and not any((q+1 in cs) or (q-1 in cs) or (q+100 in cs) or (q-100 in cs) for q in keys): continue
                    opts.append((keys,r0,c0))
            if not opts: ok=False; break
            p=rng.ni(len(opts))
            for q in opts[p][0]:
                if q not in cs: cs.add(q); cells.append(q)
            pr[k]=opts[p][1]; pc[k]=opts[p][2]
        if ok: return cells,pr,pc
    return None
def count(keys,pool,cap):
    kin=set(keys); srt=sorted(keys); used=set(); taken=[False]*len(pool); cnt=[0]
    def go():
        if cnt[0]>=cap: return
        k=next((q for q in srt if q not in used),None)
        if k is None: cnt[0]+=1; return
        r,c=k//10,k%10
        for i in range(len(pool)):
            if taken[i]: continue
            H,W,sc=SH[pool[i]]
            for ay,ax in sc:
                if any(c-ax+x<0 or c-ax+x>=10 for y,x in sc): continue
                pl=[(r-ay+y)*10+(c-ax+x) for y,x in sc]
                if any(q<0 or q>=100 or q not in kin or q in used for q in pl): continue
                taken[i]=True; used.update(pl); go(); taken[i]=False; used.difference_update(pl)
                if cnt[0]>=cap: return
    go(); return cnt[0]
def build(seed,tier):
    T=TIERS[tier]; rng=Mul(i32(seed)); best=None
    for rnd in range(300):
        mid=list(range(33)); shuffle(mid,rng); pool=mid[:T[0]]; targets=[]; ok=True
        for t in range(3):
            idx=list(range(len(pool))); shuffle(idx,rng); use=idx[:T[1][t]]
            R,C,H,W=REG[t]; a=assemble([pool[i] for i in use],H,W,rng)
            if a is None: ok=False; break
            cells,pr,pc=a
            rs=[q//100 for q in cells]; cs=[q%100 for q in cells]
            dr=R+math.floor((H-(max(rs)-min(rs)+1))/2)-min(rs); dc=C+math.floor((W-(max(cs)-min(cs)+1))/2)-min(cs)
            keys=[(q//100+dr)*10+(q%100+dc) for q in cells]
            targets.append({"keys":keys,"sol":[[use[k],pr[k]+dr,pc[k]+dc] for k in range(len(use))]})
        if not ok: continue
        inb=True
        for i,t in enumerate(targets):
            n=count(t["keys"],pool,99); t["solutions"]=n
            if n<T[2][i] or n>T[3][i]: inb=False
        best={"pool":pool,"targets":targets}
        if inb: break
    return best
g=json.load(open(sys.argv[1]))
bad=0
for c in g["prng"]:
    r=Mul(c["seed"]); bad+= [r.nu() for _ in c["values"]]!=c["values"]
for c in g["hash2"]: bad+= hash2(c["a"],c["b"])!=c["h"]
for c in g["tierFor"]: bad+= tierFor(c["base"],c["idx"],c["b"])!=c["tier"]
def eq(a,b): return a["pool"]==b["pool"] and all(x["keys"]==y["keys"] and x["sol"]==y["sol"] and x["solutions"]==y["solutions"] for x,y in zip(a["targets"],b["targets"]))
for c in g["build"]: bad+= not eq(build(c["seed"],c["tier"]),c["level"])
for c in g["generate"]:
    num=c["num"]; b=num//20; base=c["bases"][b] if b<len(c["bases"]) else 1
    t=tierFor(base or 1,num%20,b); s=hash2(c["playerSeed"],num); bad+= (t!=c["tier"]) or (s!=c["seed"]) or not eq(build(s,t),c["level"])
for c in g["daily"]: bad+= not eq(build(hash2(c["dayKey"],0x5eed),2),c["level"])
print("mismatches:",bad)
