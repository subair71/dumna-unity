"""Dumna test service. Bind only to loopback, behind a rate-limited HTTPS reverse proxy."""
import hashlib,json,os,re,sqlite3
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer

DB=os.environ.get("CAMP_DB","camp.sqlite")
def init():
    with sqlite3.connect(DB) as c:
        c.executescript("""create table if not exists saves(id text primary key,rev integer,score integer,state text);
        create table if not exists errors(id text primary key,n integer);""")

def valid(s):
    if type(s)!=dict:return False
    for key,cap in dict(wallet=10**8,longest=10**9,metres=10**9,runs=10**7,day=100000,boxes=10**6,
                        pickups=10**9,outfit=2,owned=7,weekly=3000,medals=63,bestTrial=1441).items():
        if type(s.get(key))!=int or not 0<=s[key]<=cap:return False
    for key,cap in [('levels',3),('progress',500),('records',s['longest'])]:
        a=s.get(key)
        if type(a)!=list or len(a)!=3 or any(type(v)!=int or not 0<=v<=cap for v in a):return False
    return (max(s['records'])==s['longest']<=s['metres'] and s['owned']&1 and s['owned']&(1<<s['outfit'])
            and s['pickups']<=s['metres'] and s['bestTrial']<=s['longest'])

def handle(user,action,data):
    with sqlite3.connect(DB,timeout=4) as db:
        db.execute("begin immediate")
        row=db.execute("select rev,score,state from saves where id=?",(user,)).fetchone()
        rev=row[0] if row else 0
        if action=='save':
            s=data.get('state')
            if data.get('revision')!=rev:return 409,{}
            if not valid(s):return 422,{}
            if row:
                old=json.loads(row[2])
                if any(s[k]<old[k] for k in ('metres','runs','longest','pickups','day')):return 409,{}
                if s['longest']>old['longest'] and s['metres']-old['metres']<s['longest']:return 422,{}
            rev+=1
            db.execute("insert or replace into saves values(?,?,?,?)",(user,rev,s['longest'],json.dumps(s)))
        elif action=='load':
            if not row:return 404,{}
            return 200,dict(state=json.loads(row[2]),revision=rev)
        elif action=='errors':
            if type(data.get('count'))!=int or not 0<=data['count']<=99999:return 422,{}
            db.execute("insert or replace into errors values(?,?)",(user,data['count']))
            return 200,dict(revision=rev)
        elif action!='board':return 404,{}
        top=db.execute("select id,score from saves order by score desc,id limit 3")
        return 200,dict(revision=rev,board='   '.join(f'{i[:4]} {v}m' for i,v in top) or 'No scores yet')

class Camp(BaseHTTPRequestHandler):
    def do_POST(self):
        key=self.headers.get('Authorization','')
        if not re.fullmatch('Bearer [0-9a-f]{32}',key):return self.send_error(401)
        try:
            n=int(self.headers['Content-Length'])
            if not 0<n<=8192:return self.send_error(413)
            data=json.loads(self.rfile.read(n))
            if type(data)!=dict:return self.send_error(400)
            code,result=handle(hashlib.sha256(key.encode()).hexdigest(),self.path[1:],data)
        except (TypeError,ValueError):return self.send_error(400)
        body=json.dumps(result).encode()
        self.send_response(code)
        self.send_header("Content-Type","application/json")
        self.send_header("Cache-Control","no-store")
        self.send_header("Content-Length",str(len(body)))
        self.end_headers()
        self.wfile.write(body)
if __name__=='__main__':
    init()
    ThreadingHTTPServer(('127.0.0.1',8620),Camp).serve_forever()
