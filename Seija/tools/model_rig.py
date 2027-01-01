#!/usr/bin/env python3
"""Squelette animé de Seija (scène Godot) : poses clés, cheveux, jupe et rubans simulés, et un étage « Sens » qui la retourne.
Moteur repris de Doremi/scripts/model_rig.py. Unités : pixels du dessin (1024 × 1536), degrés horaires, secondes.
Lit mod/pck/images/seija/model/*.png et tools/model_layers.json ; écrit le squelette et les scènes de combat, du marchand et du feu de camp.
Le code qui joue les gestes et la culbute est dans mod/src/Visuals/SeijaModel.cs.
    uv run --with numpy --with pillow tools/model_rig.py"""
import json, math
from pathlib import Path
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parent.parent; PCK=ROOT/'mod/pck'
RIG=PCK/'images/seija/model'; LAYERS=json.loads((ROOT/'tools/model_layers.json').read_text()); RES='res://images/seija/model'
SCALE=.235                                                # 330 px de haut en combat, comme Doremy
SOL,PIVOT,FPS,SIM=(505,1500),760,30,240          # point au sol ; hauteur autour de laquelle elle se retourne
BONES={
 'root':(None,505,1500),'hips':('root',505,690),'spine':('hips',500,640),'chest':('spine',485,560),'neck':('chest',415,410),'head':('neck',425,365),
 'hair_b':('head',350,235),'hair_b2':('hair_b',265,262),'hair_u':('head',350,165),'hair_d':('head',360,310),'lock':('head',445,280),'lock2':('lock',442,340),
 'arm_l':('chest',340,455),'fore_l':('arm_l',255,585),'hand_l':('fore_l',392,700),
 'arm_r':('chest',535,490),'fore_r':('arm_r',600,578),'hand_r':('fore_r',750,500),
 'fringe':('chest',320,415),'tie':('chest',497,452),
 'thigh_l':('hips',560,800),'shin_l':('thigh_l',612,1025),'foot_l':('shin_l',482,1285),
 'thigh_r':('hips',590,770),'shin_r':('thigh_r',845,770),'foot_r':('shin_r',775,1075),
 'sk_l':('hips',430,720),'sk_l2':('sk_l',335,850),'sk_l3':('sk_l2',265,970),
 'sk_m':('hips',490,730),'sk_m2':('sk_m',450,880),'sk_m3':('sk_m2',430,1000),
 'sk_n':('hips',545,730),'sk_n2':('sk_n',610,860),'sk_n3':('sk_n2',650,950),
 'sk_r':('hips',590,690),'sk_r2':('sk_r',730,700),'sk_r3':('sk_r2',830,715),
 'bow':('hips',400,670),'rib_a':('bow',290,730),'rib_a2':('rib_a',205,730),'rib_a3':('rib_a2',125,740),
 'rib_b':('bow',325,770),'rib_b2':('rib_b',240,815),'rib_b3':('rib_b2',165,860)}
TIPS={'head':(470,130),'hair_b2':(170,280),'hair_u':(215,205),'hair_d':(265,365),'lock2':(462,395),'hand_l':(490,665),'hand_r':(818,612),'fringe':(245,465),'tie':(505,498),
 'foot_l':(495,1445),'foot_r':(792,1235),'sk_l3':(205,1050),'sk_m3':(430,1110),'sk_n3':(675,1015),'sk_r3':(905,775),'rib_a3':(48,785),'rib_b3':(110,915),'hips':(505,640),'chest':(440,440),'bow':(290,700)}
# raideur, amortissement, part de gravité, sensibilité au mouvement, butée en degrés
CHAINS={'hair_b':(150,14,.2,.6,13),'hair_b2':(95,10,.2,.8,18),'hair_u':(150,14,.2,.6,13),'hair_d':(130,13,.25,.6,14),'lock':(210,17,.06,.35,4),'lock2':(130,12,.06,.45,7),
 'fringe':(170,14,.3,.5,8),'tie':(120,10,.4,.7,16),
 'sk_l':(120,14,.4,.7,9),'sk_l2':(90,11,.3,.8,11),'sk_l3':(70,9,.25,.9,14),'sk_m':(130,14,.4,.7,8),'sk_m2':(95,11,.3,.8,10),'sk_m3':(75,9,.25,.9,13),
 'sk_n':(130,14,.4,.7,8),'sk_n2':(95,11,.3,.8,10),'sk_n3':(75,9,.25,.9,13),'sk_r':(130,14,.2,.6,8),'sk_r2':(95,11,.2,.7,10),'sk_r3':(70,9,.2,.9,14),
 'bow':(150,14,.2,.5,8),'rib_a':(80,10,.1,.8,16),'rib_a2':(58,8,.1,.9,20),'rib_a3':(48,7,.1,1,26),'rib_b':(80,10,.1,.8,16),'rib_b2':(58,8,.1,.9,20),'rib_b3':(48,7,.1,1,26)}
WIND={'hair_b':(2,.3),'hair_b2':(3.4,1),'hair_u':(2.2,.7),'hair_d':(2,1.2),'lock':(.8,.4),'lock2':(2,1),'tie':(3,.4),'fringe':(1,.2),
 'sk_l':(1,.2),'sk_l2':(1.8,.8),'sk_l3':(3.2,1.5),'sk_m':(.8,.6),'sk_m2':(1.5,1.2),'sk_m3':(2.8,1.9),'sk_n':(.8,1),'sk_n2':(1.5,1.6),'sk_n3':(2.8,2.3),'sk_r':(.6,1.2),'sk_r2':(1.2,1.8),'sk_r3':(3,2.5),
 'bow':(1.4,0),'rib_a':(4,.4),'rib_a2':(7,1.2),'rib_a3':(10,2.1),'rib_b':(4,.9),'rib_b2':(7,1.7),'rib_b3':(10,2.6)}
RIGIDE={'head':0}
# Souplesse des gestes : chaque os rattrape sa pose clé comme un ressort (vivacité, amortissement). Plus il est loin du bassin, plus il traîne et dépasse.
SOUPLE={'hips':(58,.8),'spine':(52,.72),'chest':(46,.66),'head':(34,.52),'arm_r':(44,.62),'fore_r':(35,.52),'hand_r':(28,.46),'arm_l':(40,.6),'fore_l':(40,.6),
 'thigh_l':(44,.64),'shin_l':(33,.52),'foot_l':(26,.46),'thigh_r':(41,.62),'shin_r':(31,.5),'foot_r':(25,.46)}
FACES=['f_calme','f_calme_clin','f_attente','f_clin','f_langue','f_cri','f_rire','f_mal','f_ko']
MESHES=[  # de l'arrière vers l'avant : calque, pas de la grille, os et épaisseur rigide
 ('bow',18,{'hips':10,'bow':50,'rib_a':18,'rib_a2':20,'rib_a3':26,'rib_b':18,'rib_b2':22,'rib_b3':28}),
 ('arm_r',14,{'arm_r':28,'fore_r':14,'hand_r':14}),
 ('leg_l',18,{'thigh_l':42,'shin_l':38,'foot_l':42}),('leg_r',18,{'thigh_r':42,'shin_r':38,'foot_r':42}),
 ('skirt',24,{'hips':26,'sk_l':34,'sk_l2':44,'sk_l3':54,'sk_m':34,'sk_m2':44,'sk_m3':54,'sk_n':34,'sk_n2':44,'sk_n3':50,'sk_r':34,'sk_r2':44,'sk_r3':50}),
 ('body',18,{'hips':14,'spine':26,'chest':60,'neck':22}),('belt',20,{'hips':20,'spine':14}),
 ('collar',12,{'chest':40,'fringe':18,'tie':8}),
 ('hair_b',16,{'head':96,'hair_u':24,'hair_b':26,'hair_b2':26,'hair_d':26}),('horn_far',80,RIGIDE),('skin',80,RIGIDE),
 *((f,200,RIGIDE) for f in FACES),
 ('hair_f',10,{'head':40,'lock':20,'lock2':24}),('horn',80,RIGIDE),
 ('arm_l',14,{'arm_l':44,'fore_l':28,'hand_l':34})]
SEGMENTS={('skirt','hips'):((440,665),(575,650)),('body','spine'):((420,625),(570,610)),('body','hips'):((420,650),(570,640)),('body','chest'):((400,500),(520,520)),('belt','hips'):((420,640),(575,618)),
 ('belt','spine'):((420,610),(575,590)),('collar','chest'):((370,400),(470,430)),('head','head'):((440,150),(520,300)),('hair_b','head'):((420,150),(500,380)),('hair_f','head'):((470,170),(570,260)),
 ('bow','hips'):((430,640),(480,625)),('arm_l','arm_l'):((335,440),(265,560)),('tie','tie'):((497,452),(505,498))}

def ease(n,u): return {'io':lambda:u*u*(3-2*u),'in':lambda:u**3,'out':lambda:1-(1-u)**3,'lin':lambda:u,'back':lambda:1+2.4*(u-1)**3+1.4*(u-1)**2}[n]()
def table(times,eases,rows):
    for n,v in rows.items(): assert len(v)==len(times)==len(eases)+1,(n,v)
    return {n:[(t,x,e) for t,x,e in zip(times,v,['io']+eases)] for n,v in rows.items()}
def wave(L,cycles,amp,delay=0.,mean=0.):
    n=cycles*8; return [(L*i/n,mean+amp*math.sin(2*math.pi*(cycles*i/n-delay)),'lin') for i in range(n+1)]

ANIMS={
 # Au repos ('calme'), sourire en coin bouche fermée ; le sourire à pleines dents est celui des gestes où elle prépare un mauvais coup.
 # Elle flotte, bat des jambes et pointe le sol du doigt.
 'Idle':dict(length=8,loop=True,calme=True,face={'f_calme_clin':[(1.5,1.62),(3.6,3.72),(7.1,7.22)]},pose={
  'hips.y':wave(8,2,20),'hips.x':wave(8,1,7,.1),'hips':wave(8,1,1.5,.15),'spine':wave(8,2,1.2,.1),'chest':wave(8,2,1.4,.2),'chest.s':wave(8,2,.012,.1,.012),
  'head':[(0,0,'io'),(1.2,-2,'io'),(2.8,2,'io'),(4.3,0,'io'),(4.75,-7,'out'),(5.1,4,'io'),(5.8,2,'io'),(6.6,-1,'io'),(8,0,'io')],
  'arm_r':[(0,0,'io'),(2,-4,'io'),(4.3,1,'io'),(4.8,-9,'out'),(5.7,-6,'io'),(6.8,1,'io'),(8,0,'io')],
  'fore_r':[(0,0,'io'),(2.2,-3,'io'),(4.3,1,'io'),(4.8,-8,'out'),(5.8,-5,'io'),(7,1,'io'),(8,0,'io')],
  'hand_r':[(0,0,'io'),(.9,-14,'io'),(1.15,4,'out'),(1.4,-12,'io'),(1.65,3,'out'),(2.6,0,'io'),(6.6,0,'io'),(6.9,-13,'io'),(7.15,3,'out'),(8,0,'io')],
  'arm_l':wave(8,2,1.6,.3),'fore_l':wave(8,2,-1.6,.3),
  'thigh_l':wave(8,2,4,.2),'shin_l':wave(8,2,8,.32,2),'foot_l':wave(8,2,6,.45),'thigh_r':wave(8,2,3,.7),'shin_r':wave(8,2,9,.82,2),'foot_r':wave(8,2,7,.95)}),
 # Doigt tendu : elle se ramasse, puis désigne la cible de tout l'élan du corps.
 'Attack':dict(length=.95,face={'f_cri':[(.1,.62)]},pose=table([0,.09,.135,.19,.28,.5,.95],['out','io','in','out','io','io'],{
  'hips.x':[0,-58,-64,96,128,116,0],'hips.y':[0,22,26,-6,-12,-6,0],'hips':[0,-9,-10,10,13,10,0],'spine':[0,-8,-9,7,9,7,0],'chest':[0,-9,-10,7,10,8,0],'head':[0,12,14,-12,-16,-12,0],
  'arm_r':[0,34,38,-34,-46,-42,0],'fore_r':[0,-70,-76,16,30,26,0],'hand_r':[0,-20,-24,-50,-62,-56,0],'arm_l':[0,-10,-12,16,20,16,0],'fore_l':[0,8,10,-14,-18,-14,0],
  'thigh_l':[0,-10,-12,22,30,24,0],'shin_l':[0,16,18,22,14,12,0],'thigh_r':[0,-10,-12,14,20,16,0],'shin_r':[0,20,22,18,8,8,0],'foot_l':[0,6,8,16,18,12,0]})),
 # Coup de sandale.
 'Attack2':dict(length=1.0,face={'f_cri':[(.1,.6)]},pose=table([0,.085,.125,.185,.28,.52,1.0],['out','io','in','out','io','io'],{
  'hips.x':[0,-44,-50,88,120,108,0],'hips.y':[0,-34,-40,-26,-18,-14,0],'hips':[0,9,10,-20,-26,-22,0],'spine':[0,7,8,-6,-8,-6,0],'chest':[0,7,8,-4,-5,-4,0],'head':[0,-9,-11,20,26,21,0],
  'thigh_r':[0,-8,-10,6,10,8,0],'shin_r':[0,38,44,-58,-66,-56,0],'foot_r':[0,14,16,-18,-24,-18,0],'thigh_l':[0,-14,-16,30,38,32,0],'shin_l':[0,22,26,16,8,10,0],
  'arm_r':[0,-14,-16,34,44,36,0],'fore_r':[0,-20,-24,10,16,12,0],'arm_l':[0,-8,-10,20,26,20,0],'fore_l':[0,6,8,-16,-22,-16,0]})),
 # Sort : elle se ramasse, le bras balaie un grand arc et le doigt qui pointait vers le bas claque vers le ciel, puis redescend par l'extérieur.
 'Cast':dict(length=1.2,face={'f_langue':[(.26,.9)]},pose=table([0,.1,.19,.27,.5,.76,1.2],['out','in','out','io','io','io'],{
  'hips.y':[0,26,-14,-54,-46,-40,0],'hips.x':[0,-14,2,12,8,5,0],'hips':[0,5,-3,-8,-5,-4,0],'spine':[0,7,-2,-8,-5,-4,0],'chest':[0,8,-2,-11,-7,-5,0],'chest.s':[0,-.012,.01,.034,.026,.014,0],'head':[0,10,6,-10,-3,-5,0],
  'arm_r':[0,9,-24,-47,-44,-40,0],'fore_r':[0,16,20,-4,4,8,0],'hand_r':[0,10,6,-78,-64,-58,0],'arm_l':[0,4,-2,-9,-6,-4,0],'fore_l':[0,-3,1,7,5,3,0],
  'thigh_l':[0,-15,0,17,12,8,0],'shin_l':[0,22,14,8,20,16,0],'thigh_r':[0,9,-2,-17,-11,-8,0],'shin_r':[0,4,14,30,20,18,0],'foot_l':[0,-6,4,22,14,8,0],'foot_r':[0,-5,2,22,12,8,0]})),
 # Garde : elle se replie derrière son genou.
 'Guard':dict(length=.95,calme=True,face={'f_calme_clin':[(.06,.2)]},pose=table([0,.1,.2,.3,.6,.95],['out','in','out','io','io'],{
  'hips.x':[0,10,-34,-26,-28,0],'hips.y':[0,-14,26,18,20,0],'hips':[0,-3,8,6,6,0],'spine':[0,-4,10,8,8,0],'chest':[0,-4,12,9,10,0],'head':[0,-4,-8,-6,-6,0],
  'arm_r':[0,-10,10,6,7,0],'fore_r':[0,-10,-72,-64,-66,0],'hand_r':[0,0,-70,-64,-66,0],'arm_l':[0,4,-8,-6,-6,0],'thigh_r':[0,4,-24,-20,-21,0],'shin_r':[0,0,34,28,30,0],'thigh_l':[0,4,-34,-28,-30,0],'shin_l':[0,6,40,34,36,0]})),
 # Coup reçu : le ventre part en arrière et le corps se plie autour, la tête et les membres suivent, puis elle bat des jambes pour se rétablir.
 'Hit':dict(length=.85,calme=True,face={'f_mal':[(0,.52)]},pose=table([0,.035,.1,.24,.42,.61,.85],['out','io','io','io','io','io'],{
  'hips.x':[0,-76,-118,-88,-34,-6,0],'hips.y':[0,-14,-26,10,18,4,0],'hips':[0,-13,-21,-8,6,2,0],'spine':[0,6,10,-4,-3,1,0],'chest':[0,10,15,-7,-5,2,0],'head':[0,-14,20,-12,6,-2,0],
  'arm_r':[0,-22,-46,-20,12,5,0],'fore_r':[0,16,30,8,-10,3,0],'hand_r':[0,18,-14,-26,12,-6,0],'arm_l':[0,-5,-12,3,5,-1,0],'fore_l':[0,4,9,-2,-4,1,0],
  'thigh_l':[0,-24,-42,-12,10,-3,0],'shin_l':[0,-8,16,30,-6,8,0],'foot_l':[0,-10,12,20,-8,4,0],'thigh_r':[0,-14,-26,-20,4,3,0],'shin_r':[0,-12,-18,26,14,-5,0],'foot_r':[0,-10,-14,20,8,-4,0]})),
 # Bascule : le corps se groupe pendant que l'étage « Sens » fait la culbute.
 'Flip':dict(length=.75,face={'f_rire':[(.1,.7)]},pose=table([0,.1,.24,.38,.52,.75],['out','io','io','out','io'],{
  'hips.y':[0,16,-10,-10,6,0],'hips':[0,4,8,6,-3,0],'spine':[0,8,16,12,-5,0],'chest':[0,8,16,12,-6,0],'head':[0,8,16,10,-7,0],
  'arm_r':[0,14,26,20,-22,0],'fore_r':[0,-16,-34,-26,-6,0],'hand_r':[0,-6,-14,-8,6,0],'arm_l':[0,3,6,4,-6,0],'thigh_l':[0,-24,-58,-44,14,0],'shin_l':[0,30,72,56,2,0],'thigh_r':[0,-10,-26,-20,6,0],'shin_r':[0,14,34,26,-14,0]})),
 # Victoire : elle s'accroupit, bondit le doigt au ciel en ramenant les talons, puis retombe en ricanant.
 'Victory':dict(length=1.45,next='VictoryIdle',face={'f_rire':[(.16,99)]},pose=table([0,.15,.27,.4,.64,.88,1.1,1.45],['out','in','out','io','in','out','io'],{
  'hips.x':[0,-10,2,14,16,8,2,0],'hips.y':[0,50,-50,-134,-118,6,-22,-30],'hips':[0,8,-4,-11,-5,3,-4,-3],'spine':[0,10,-2,-10,-5,4,-6,-5],'chest':[0,11,-3,-13,-6,5,-9,-6],'head':[0,12,8,-18,-6,6,-14,-9],
  'arm_r':[0,8,-26,-46,-44,-28,-46,-42],'fore_r':[0,18,22,-2,10,24,8,14],'hand_r':[0,10,4,-92,-66,-40,-84,-72],'arm_l':[0,5,-2,-10,-6,4,-3,0],'fore_l':[0,-4,1,8,5,-3,2,0],
  'thigh_l':[0,-32,8,24,4,-20,8,4],'shin_l':[0,46,10,8,40,34,8,14],'foot_l':[0,-10,14,26,10,-8,4,0],'thigh_r':[0,10,-6,-24,-4,8,-9,-6],'shin_r':[0,12,20,48,30,2,22,18],'foot_r':[0,-8,10,26,12,-6,4,0]})),
 'VictoryIdle':dict(length=2,loop=True,face={'f_rire':[(0,99)]},pose={
  'hips.y':wave(2,1,14,.25,-16),'hips':[(0,-3,'io')],'spine':[(0,-5,'io')],'chest':wave(2,2,2.4,0,-6),'head':wave(2,2,3.4,.1,-9),'arm_r':wave(2,1,4,0,-42),'fore_r':wave(2,2,6,0,14),'hand_r':wave(2,2,14,.1,-72),
  'thigh_l':wave(2,1,6,0,4),'shin_l':wave(2,1,11,.1,14),'thigh_r':wave(2,1,5,.5,-6),'shin_r':wave(2,1,12,.6,18)}),
 # Feu de camp : allongée en l'air, les yeux fermés, un pied qui se balance.
 'Rest':dict(length=6,loop=True,face={'f_calme_clin':[(0,99)]},pose={
  'hips.y':wave(6,2,16,0,120),'hips':wave(6,1,2,.1,-34),'spine':[(0,-3,'io')],'chest':wave(6,2,1.6,.1,-3),'chest.s':wave(6,2,.016,0,.016),'head':wave(6,2,2.4,.15,12),
  'arm_r':wave(6,2,3,.2,16),'fore_r':wave(6,2,4,.3,34),'hand_r':wave(6,2,6,.4,-10),
  'thigh_l':wave(6,2,2,.2,-22),'shin_l':wave(6,3,10,.3,26),'foot_l':wave(6,3,7,.45,6),'thigh_r':[(0,8,'io')],'shin_r':wave(6,2,4,.1,20)}),
 # Mort : projetée en arrière, elle lutte un instant puis tombe sur le dos.
 'Dead':dict(length=2.4,hold=True,face={'f_mal':[(0,1.1)],'f_ko':[(1.1,99)]},pose=table([0,.1,.32,.6,1.0,1.12,1.3,2.4],['out','io','io','in','out','io','io'],{
  'hips.x':[0,-80,-96,-90,-120,-122,-122,-122],'hips.y':[0,-30,-60,-20,628,596,628,628],'hips':[0,-16,-18,-26,-80,-76,-84,-84],'spine':[0,-10,-6,-8,-4,-8,-2,-2],'chest':[0,-12,-4,-8,-2,-8,0,0],'head':[0,-18,6,-8,14,0,16,16],
  'arm_r':[0,-36,-20,-50,-20,-44,42,44],'fore_r':[0,-20,-20,-10,30,10,58,60],'hand_r':[0,-20,-30,-30,-20,-40,-30,-30],'arm_l':[0,-10,-4,4,-24,-20,-34,-34],'fore_l':[0,0,0,0,10,8,16,16],
  'thigh_l':[0,-24,-14,-30,-6,-18,2,2],'shin_l':[0,-8,20,30,14,26,10,10],'thigh_r':[0,-14,-6,-10,24,8,34,34],'shin_r':[0,-20,10,20,20,14,26,26],
  'sk_l':[0,0,0,4,-34,-26,-46,-46],'sk_l2':[0,0,0,0,-8,-4,-12,-12],'sk_m':[0,0,0,2,-16,-10,-20,-20],'sk_n':[0,0,0,0,-14,-8,-16,-16],
  'bow':[0,0,0,0,60,46,84,84],'rib_a':[0,0,0,0,8,4,10,10],'rib_b':[0,0,0,0,30,14,34,34]})),
}

def sample(keys,times):
    out,j=np.empty(len(times)),0
    for i,t in enumerate(times):
        while j+1<len(keys) and keys[j+1][0]<=t+1e-9: j+=1
        if j==len(keys)-1 or t<keys[0][0]: out[i]=keys[j][1]
        else:
            (t0,v0,_),(t1,v1,e)=keys[j],keys[j+1]; out[i]=v0+(v1-v0)*ease(e,(t-t0)/(t1-t0))
    return out
def local(b):
    p,x,y=BONES[b]; return np.zeros(2) if p is None else np.array([x-BONES[p][1],y-BONES[p][2]],float)
def rot(v,a): c,s=np.cos(a),np.sin(a); return np.stack([v[...,0]*c-v[...,1]*s,v[...,0]*s+v[...,1]*c],-1)
def tip(b):
    p=TIPS.get(b) or next((v[1:] for v in BONES.values() if v[0]==b),None); return np.array([p[0]-BONES[b][1],p[1]-BONES[b][2]],float)
def spring(b,target,parent,acc):
    k,c,_,drive,limit=CHAINS[b]; ux,uy=tip(b); size,limit,dt=max(math.hypot(ux,uy),70)**2,math.radians(limit),1/SIM; a,w,out=float(target[0]),0.,[]
    for goal,g,(ax,ay) in zip(target.tolist(),parent.tolist(),acc.tolist()):
        s,co=math.sin(a+g),math.cos(a+g); q=-((ux*co-uy*s)*ay-(ux*s+uy*co)*ax)/size
        w+=(k*(goal-a)-c*w+drive*min(300.,max(-300.,q)))*dt; a+=w*dt
        if abs(a-goal)>limit: a,w=goal+math.copysign(limit,a-goal),w*.5
        out.append(a)
    return np.array(out)
def souple(b,v):
    """Suit la courbe v avec du retard et de l'élan ; rejoint exactement la dernière pose sur les derniers 20 %."""
    w,z=SOUPLE[b]; dt=1/SIM; a,u,out=float(v[0]),0.,[]
    for goal in v.tolist(): u+=(w*w*(goal-a)-2*z*w*u)*dt; a+=u*dt; out.append(a)
    q=np.clip((1-np.linspace(0,1,len(v)))/.2,0,1); return v+(np.array(out)-v)*q*q*(3-2*q)
def bake(an):
    L,loop,pose=an['length'],an.get('loop',False),an['pose']; cyc=max(2,math.ceil(4/L)) if loop else 1; n=round(L*SIM); base=np.arange(n if loop else n+1)/SIM
    assert not {k.split('.')[0] for k in pose}-set(BONES)
    key=lambda x:np.tile(sample(pose[x],base) if x in pose else np.zeros(len(base)),cyc)
    if not loop and not an.get('hold'): brut=key; key=lambda x:souple(x.split('.')[0],brut(x)) if x.split('.')[0] in SOUPLE and x in pose and not x.endswith('.s') else brut(x)
    N=len(base)*cyc; time=np.arange(N)/SIM; period=L/max(1,round(L/2)) if loop else 2
    ker=np.exp(-.5*(np.arange(-12,13)/5)**2); ker/=ker.sum(); ang,off,glob,pos={},{},{},{}
    tr,tl=key('thigh_r'),key('thigh_l')                       # la jupe suit les genoux
    push={'sk_r':.8*tr,'sk_r2':.12*tr,'sk_n':.35*tr+.3*tl,'sk_m':.35*tl+.05*tr,'sk_l':.22*tl}
    for b,(p,_,_) in BONES.items():
        off[b]=np.tile(local(b),(N,1))+np.stack([key(b+'.x'),key(b+'.y')],-1); ang[b]=np.radians(key(b)+push.get(b,0)); up=glob[p] if p else np.zeros(N)
        pos[b]=off[b] if p is None else pos[p]+rot(off[b],up)
        if b in CHAINS:
            pad=np.concatenate([pos[b][-13:],pos[b],pos[b][:13]]) if loop else np.pad(pos[b],((13,13),(0,0)),'edge')
            soft=np.stack([np.convolve(pad[:,i],ker,'same') for i in (0,1)],-1); acc=(np.gradient(np.gradient(soft,axis=0),axis=0)*SIM**2)[13:-13]
            amp,ph=WIND.get(b,(0,0)); calm=np.clip(1.4-time/1.2,.1,1) if an.get('hold') else 1
            ang[b]=spring(b,ang[b]+np.radians(amp)*calm*np.sin(2*math.pi*time/period-ph)-CHAINS[b][2]*np.clip(up,-.9,.9),up,acc)
        glob[b]=ang[b]+up
    step=SIM//FPS; pick=slice(N-len(base),N); fr=np.append(np.arange(0,len(base),step),0 if loop else len(base)-1); t=np.append(np.arange(0,len(base),step)/SIM,L)
    if not loop and fr[-1]==fr[-2]: fr,t=fr[:-1],t[:-1]
    cut=lambda x:x[pick][fr]
    return dict(times=t,ang={b:cut(v) for b,v in ang.items()},off={b:cut(v) for b,v in off.items()},breath=cut(key('chest.s')))
def thin(times,val,tol):
    keep,i,n=[0],0,len(times)
    while i<n-1:
        j=i+1
        while j+1<n:
            f=((times[i+1:j+1]-times[i])/(times[j+1]-times[i]))[:,None]
            if np.abs(val[i]+(val[j+1]-val[i])*f-val[i+1:j+1]).max()>tol: break
            j+=1
        keep.append(j); i=j
    if len(keep)==2 and np.abs(val[0]-val[-1]).max()<=tol: keep=[0]
    return times[keep],val[keep]
def path(b): p=BONES[b][0]; return b if p is None else path(p)+'/'+b
def weights(layer,P,bones):
    rows=[]
    for b,r in bones.items():
        a,z=(np.array(p,float) for p in SEGMENTS.get((layer,b)) or (BONES[b][1:],tip(b)+BONES[b][1:])); ab=z-a
        t=np.clip(((P-a)@ab)/max(ab@ab,1e-6),0,1); d=np.hypot(*(P-a-t[:,None]*ab).T)
        w=1/(np.maximum(d-r*.5,0)+34)**3 if layer in('skirt','bow') else 1/(np.maximum(d-r,0)+4)**3
        if b in('hair_u','hair_b','hair_d','fringe','tie','lock'): w*=np.clip(((P-a)@ab)/(ab@ab),0,1)**1.3
        rows.append(w)
    w=np.array(rows)
    if len(bones)>4: np.put_along_axis(w,np.argsort(w,0)[:-4],0,0)
    return w/w.sum(0)
vec=lambda p:'PackedVector2Array('+', '.join(f'{x:.5g}, {y:.5g}' for x,y in p)+')'
def mesh(layer,step,bones):
    l,t,W,H=LAYERS[layer]; al=np.asarray(Image.open(RIG/f'{layer}.png'))[...,3]; sx,sy=al.shape[1]/W,al.shape[0]/H; nx,ny=math.ceil(W/step),math.ceil(H/step); idx,pts,tri={},[],[]
    def v(i,j):
        if (i,j) not in idx: idx[i,j]=len(pts); pts.append((min(i*step,W),min(j*step,H)))
        return idx[i,j]
    for j in range(ny):
        for i in range(nx):
            if al[int(j*step*sy):int((j+1)*step*sy)+2,int(i*step*sx):int((i+1)*step*sx)+2].any():
                a,b,c,d=v(i,j),v(i+1,j),v(i+1,j+1),v(i,j+1); tri+=[(a,b,c),(a,c,d)]
    p=np.array(pts,float); w=weights(layer,p+(l,t),bones)
    sk='['+', '.join(f'"{path(b)}", PackedFloat32Array({", ".join(f"{x:.3g}" for x in w[i])})' for i,b in enumerate(bones))+']'
    vis='visible = false\n' if layer in FACES[1:] else ''
    return (f'[node name="{layer}" type="Polygon2D" parent="Sens/Corps"]\n{vis}texture = ExtResource("{layer}")\nskeleton = NodePath("../Skeleton")\npolygon = {vec(p+(l-SOL[0],t-SOL[1]))}\nuv = {vec(p*(sx,sy))}\n'
            f'polygons = [{", ".join("PackedInt32Array(%d, %d, %d)"%q for q in tri)}]\nbones = {sk}\n')
def track(i,p,t,v,disc=False):
    return (f'tracks/{i}/type = "value"\ntracks/{i}/imported = false\ntracks/{i}/enabled = true\ntracks/{i}/path = NodePath("{p}")\ntracks/{i}/interp = 1\ntracks/{i}/loop_wrap = true\ntracks/{i}/keys = {{\n'
            f'"times": PackedFloat32Array({", ".join(f"{x:.4g}" for x in t)}),\n"transitions": PackedFloat32Array({", ".join("1" for _ in t)}),\n"update": {int(disc)},\n"values": [{", ".join(v)}]\n}}\n')
def animation(name,sp):
    b0=bake(sp); T=b0['times']; out=[f'[sub_resource type="Animation" id="{name}"]\nresource_name = "{name}"\nlength = {sp["length"]}\n'+('loop_mode = 1\n' if sp.get('loop') else '')]
    add=lambda p,t,v,d=False:out.append(track(len(out)-1,p,t,v,d))
    for b in BONES:
        nd='Sens/Corps/Skeleton/'+path(b); t,v=thin(T,np.unwrap(b0['ang'][b])[:,None],.002); add(nd+':rotation',t,[f'{x[0]:.4f}' for x in v])
        if b=='hips': t,v=thin(T,b0['off'][b],.3); add(nd+':position',t,[f'Vector2({x:.2f}, {y:.2f})' for x,y in v])
    t,v=thin(T,1+b0['breath'][:,None],.0008); add(f'Sens/Corps/Skeleton/{path("chest")}:scale',t,[f'Vector2({1+(y[0]-1)*.6:.4f}, {y[0]:.4f})' for y in v])
    repos='f_calme' if sp.get('calme') else 'f_attente'; ev={0.:repos}                                       # un seul visage visible à la fois
    for f,sl in sp.get('face',{}).items():
        for a,z in sl:
            ev[a]=f
            if z<sp['length']: ev.setdefault(z,repos)
    for x in (.06,.21):
        if x<sp['length'] and not any(0<t<=x for t in ev if t not in (.06,)): ev[x]=ev[0.]
    ev=sorted(ev.items())
    for f in FACES: add(f'Sens/Corps/{f}:visible',[t for t,_ in ev],[str(x==f).lower() for _,x in ev],True)
    return ''.join(out)
def culbute(name,a0,s0):
    """Demi-culbute vers l'avant avec une demi-vrille : à l'arrivée elle est tête en bas et regarde toujours à droite."""
    n=63; L=.62; t=np.linspace(0,L,n); u=np.clip((t-.04)/.5,0,1); e=u*u*(3-2*u); ang=math.radians(a0)+math.pi*e
    q=np.clip((t-.245)/.09,0,1); q=q*q*(3-2*q); sx=s0*(1-2*q); lift=-95*np.sin(np.pi*np.clip(t/L,0,1)); y=PIVOT-SOL[1]
    return (f'[sub_resource type="Animation" id="{name}"]\nresource_name = "{name}"\nlength = {L}\n'+track(0,'Sens:rotation',t,[f'{x:.4f}' for x in ang])
        +track(1,'Sens:scale',t,[f'Vector2({x:.4f}, 1)' for x in sx])+track(2,'Sens:position',t,[f'Vector2(0, {y+x:.2f})' for x in lift]))
def fixe(name,a,s): return f'[sub_resource type="Animation" id="{name}"]\nresource_name = "{name}"\nlength = 0.01\n'+track(0,'Sens:rotation',[0],[f'{math.radians(a):.5f}'])+track(1,'Sens:scale',[0],[f'Vector2({s}, 1)'])+track(2,'Sens:position',[0],[f'Vector2(0, {PIVOT-SOL[1]})'])
def main():
    out=[f'[ext_resource type="Texture2D" path="{RES}/{m[0]}.png" id="{m[0]}"]' for m in MESHES]+['']
    out+=[animation(n,s) for n,s in ANIMS.items()]+[culbute('VersEnvers',0,1),culbute('VersEndroit',180,-1),fixe('Endroit',0,1),fixe('Envers',180,-1)]
    lib=lambda i,ns:f'[sub_resource type="AnimationLibrary" id="{i}"]\n_data = {{\n'+',\n'.join(f'&"{n}": SubResource("{n}")' for n in ns)+'\n}\n'
    out+=[lib('gestes',ANIMS),lib('sens',['VersEnvers','VersEndroit','Endroit','Envers'])]
    out.append(f'[node name="SeijaRig" type="Node2D"]\n\n[node name="Sens" type="Node2D" parent="."]\nposition = Vector2(0, {PIVOT-SOL[1]})\n\n[node name="Corps" type="Node2D" parent="Sens"]\nposition = Vector2(0, {SOL[1]-PIVOT})\n\n[node name="Skeleton" type="Skeleton2D" parent="Sens/Corps"]\n')
    for b,(p,_,_) in BONES.items():
        x,y=local(b); out.append(f'[node name="{b}" type="Bone2D" parent="Sens/Corps/Skeleton{"/"+path(p) if p else ""}"]\nposition = Vector2({x:g}, {y:g})\nrest = Transform2D(1, 0, 0, 1, {x:g}, {y:g})\nauto_calculate_length_and_angle = false\nlength = 16.0\n')
    out+=[mesh(*m) for m in MESHES]
    back=[n for n,s in ANIMS.items() if not s.get('loop') and not s.get('hold')]
    bl=[f'&"{n}", &"Idle", 0.2' for n in back if 'next' not in ANIMS[n]]+['&"Victory", &"VictoryIdle", 0.15']+[f'&"Idle", &"{n}", 0.05' for n in back+['Dead']]
    out.append('[node name="AnimationPlayer" type="AnimationPlayer" parent="."]\nlibraries = {\n&"": SubResource("gestes")\n}\nautoplay = "Idle"\n'+''.join(f'next/{n} = &"{ANIMS[n].get("next","Idle")}"\n' for n in back)+f'blend_times = [{", ".join(bl)}]\n')
    out.append('[node name="SensPlayer" type="AnimationPlayer" parent="."]\nlibraries = {\n&"": SubResource("sens")\n}\nnext/VersEnvers = &"Envers"\nnext/VersEndroit = &"Endroit"\n')
    def ecrire(nom,texte): (PCK/'scenes'/f'{nom}.tscn').write_text('[gd_scene format=3]\n\n'+texte.rstrip()+'\n')
    ecrire('seija/seija_rig','\n'.join(out))
    ext='[ext_resource type="Script" path="res://src/Core/Nodes/%s.cs" id="script"]\n[ext_resource type="PackedScene" path="res://scenes/seija/seija_rig.tscn" id="rig"]\n'
    corps=lambda k,y=0,plus='':f'[node name="Visuals" parent="." instance=ExtResource("rig")]\n{plus}position = Vector2(0, {y})\nscale = Vector2({k:.4g}, {k:.4g})\n\n'
    joue=lambda a:f'[node name="AnimationPlayer" parent="Visuals"]\nautoplay = "{a}"\n\n'
    boite=lambda n,p,l,t,r,b,m='':f'[node name="{n}" type="Control" parent="{p}"]\nunique_name_in_owner = true\nlayout_mode = 3\nanchors_preset = 0\noffset_left = {l}.0\noffset_top = {t}.0\noffset_right = {r}.0\noffset_bottom = {b}.0\n{m}\n'
    point=lambda n,x,y:f'[node name="{n}" type="Marker2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2({x}, {y})\n\n'
    racine=lambda n:f'\n[node name="{n}" type="Node2D"]\nscript = ExtResource("script")\n\n'
    ecrire('creature_visuals/seija',ext%'Combat/NCreatureVisuals'+racine('Seija')+boite('FormVfx','.',0,0,0,0)+corps(SCALE,0,'unique_name_in_owner = true\n')
        +boite('Bounds','.',-115,-335,115,0,'mouse_filter = 2\n')+point('CenterPos',0,-172)+point('IntentPos',0,-380)+point('TalkPos',40,-275))
    ecrire('merchant/characters/seija_merchant',ext%'Screens/Shops/NMerchantCharacter'+racine('SeijaMerchant')+corps(SCALE*1.1)+joue('Idle'))
    ecrire('rest_site/characters/seija_rest_site',ext%'RestSite/NRestSiteCharacter'+'[ext_resource type="PackedScene" path="res://scenes/ui/selection_reticle.tscn" id="reticle"]\n'+racine('SeijaRestSite')+corps(SCALE*1.5,165)+joue('Rest')
        +'[node name="ControlRoot" type="Control" parent="."]\nlayout_mode = 3\nanchors_preset = 0\n\n[node name="SelectionReticle" parent="ControlRoot" instance=ExtResource("reticle")]\nunique_name_in_owner = true\noffset_left = -170.0\noffset_top = -230.0\noffset_right = 190.0\noffset_bottom = 160.0\n\n'
        +boite('Hitbox','ControlRoot',-170,-230,190,160)+boite('ThoughtBubbleRight','ControlRoot',120,-215,120,-215)+boite('ThoughtBubbleLeft','ControlRoot',-90,-215,-90,-215))
    print(len(BONES),'os,',len(MESHES),'maillages,',len(ANIMS)+2,'animations')
main()
