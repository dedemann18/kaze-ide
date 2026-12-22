import sys,time,math
def run(k,n):
    if k==3:
        t=0
        for i in range(1,n+1):
            if i%17<8:t+=i%97
            else:t-=i%13
        return t
    if k>=4:
        with open("fixture.txt",encoding="utf8") as f:s=f.read()
        return len(s) if k==4 else s.find("END!")
    if k==0:
        c=0
        for i in range(2,n+1):
            d=2
            while d*d<=i and i%d!=0:d+=1
            if d*d>i:c+=1
        return c
    s=0.0
    if k==1:
        for i in range(1,n+1):s+=math.sqrt(i)
        return s
    a=[0.0]*n
    for i in range(n):a[i]=float(i+1)
    for x in a:s+=x
    return s
k,n,m=map(int,sys.argv[1:])
for _ in range(m):
    t=time.perf_counter()
    r=run(k,n)
    print((time.perf_counter()-t)*1000,r)
