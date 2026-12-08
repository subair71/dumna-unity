import tempfile,os,camp
with tempfile.TemporaryDirectory() as root:
    camp.DB=os.path.join(root,'test.sqlite')
    camp.init()
    state=dict(wallet=25,longest=110,metres=150,runs=2,day=100,boxes=1,pickups=18,outfit=0,
           owned=1,weekly=150,medals=1,bestTrial=0,levels=[0,1,0],progress=[150,18,0],records=[0,110,0])
    save=dict(state=state,revision=0)
    assert camp.handle('a','save',save)[0]==200
    assert camp.handle('a','save',save)[0]==409
    assert camp.handle('b','load',{})[0]==404
    assert camp.handle('a','load',{})[1]['state']==state
    assert camp.handle('a','errors',dict(count=2))[0]==200
    assert camp.handle('b','save',dict(revision=0,state=dict(state,wallet=-5)))[0]==422
    assert camp.handle('b','save',dict(revision=0,state=dict(state,metres=240,longest=240,records=[240,0,0])))[0]==200
    assert camp.handle('a','board',{})[1]['board']=='b 240m   a 110m'
    print('Camp PASS: save/restore, ranking, invalid values, version conflicts, isolation and error counts')
