import {groom,coatLight} from './groom.mjs';
import * as T from 'three';
import {GLTFLoader} from 'three/examples/jsm/loaders/GLTFLoader.js';
const mix=T.MathUtils.lerp,smooth=T.MathUtils.smoothstep,rad=Math.PI/180;
function track(t,keys){
 let n=keys.length,x=(t%1)*n,i=Math.floor(x),f=x-i,k=j=>keys[(i+j+n)%n];
 return T.MathUtils.catmullrom?T.MathUtils.catmullrom(f,k(-1),k(0),k(1),k(2)):k(0)+.5*f*(k(1)-k(-1)+f*(2*k(-1)-5*k(0)+4*k(1)-k(2)+f*(3*(k(0)-k(1))+k(2)-k(-1))));
}
export async function tiger(){
 const raw=atob(window.media.tiger),buf=new Uint8Array(raw.length);
 for(let i=0;i<buf.length;i++)buf[i]=raw.charCodeAt(i);
 const obj=(await new GLTFLoader().parseAsync(buf.buffer,'')).scene;
 const root=new T.Group(),body=new T.Group();root.add(body);body.rotation.y=Math.PI/2;
 const bones=[];let fur;
 function bone(parent,x,y,z=0){
  const b=new T.Bone();b.origin=new T.Vector3(x,y,z);b.position.copy(b.origin);
  if(parent)b.position.sub(parent.origin);
  (parent||body).add(b); b.id3=bones.length;bones.push(b);return b;
 }
 const spine=bone(null,0,.81),hip=bone(spine,-.34,.81),chest=bone(spine,.22,.83),head=bone(chest,.68,.96);
 const tail=[bone(hip,-.91,.81)];
 for(const [x,y,z] of [[-1.08,.72,-.03],[-1.24,.54,-.08],[-1.38,.46,-.19]])tail.push(bone(tail.at(-1),x,y,z));
 const legs=[];
 for(let fore=0;fore<2;fore++)for(let side=0;side<2;side++){
  const z=side?.21:-.21;
  const a=bone(fore?chest:hip,fore?.315:-.67,.82,z);
  const b=bone(a,fore?.277:-.50,fore?.542:.56,z);
  const c=bone(b,fore?.355:-.67,fore?.205:.24,z);
  const paw=bone(c,fore?.393:-.61,.066,z);
  legs.push([a,b,c,paw]);
 }
 body.updateMatrixWorld(true);
 const skeleton=new T.Skeleton(bones);
 obj.updateMatrixWorld(true);
 obj.traverse(m=>{
  if(!m.isMesh)return;
  const g=m.geometry.clone().applyMatrix4(m.matrixWorld),p=g.attributes.position;
  const ids=[],weights=[];
  if(p.count>10000){
   for(let j=0;j<p.count;j++){
    const x=p.getX(j),y=p.getY(j),z=p.getZ(j);
    const bulge=.16*Math.exp(-((x+.61)**2)/.075-((y-.74)**2)/.068)+.12*Math.exp(-((x-.3)**2)/.095-((y-.77)**2)/.065);
    p.setZ(j,z*(1+bulge));if(x< -1.02)p.setX(j,x+(x+1.02)*.35);
   }
  }
  for(let i=0;i<p.count;i++){
   const x=p.getX(i),y=p.getY(i),z=p.getZ(i);
   let arr=[];
   function pair(a,b,t){arr=[[a,1-t],[b,t]];}
   if(x<-.94 && y>.35){
    let f=Math.min(3,Math.max(0,(-x-.94)/.16)),j=Math.floor(f);
    pair(tail[j],tail[Math.min(3,j+1)],f-j);
   }else if(x>.56&&y>.68)pair(chest,head,smooth(x,.56,.88));
   else{
    const fore=x>-.18, parent=fore?chest:hip;
    const foot=legs[(fore?2:0)+(z>0?1:0)];
    const outer=smooth(Math.abs(z),.038,.158),width=fore?smooth(x,.105,.23)*(1-smooth(x,.48,.66)):(1-smooth(x,-.45,-.30));
    let influence=width*(1-smooth(y,.52,.963))*outer;
    if(y<.47)influence=1;
    if(influence>.0001){
     const k=y<.15?2:y<(fore?.38:.395)?1:0;
     const cy=foot[k+1].origin.y,range=[.129,.084,.042][k];
     const w=smooth(y,cy-range,cy+range);
     arr=[[parent,1-influence],[foot[k],influence*w],[foot[k+1],influence*(1-w)]];
    }else pair(spine,parent,smooth(Math.abs(x),.015,.38));
   }
   for(let j=0;j<4;j++){ids.push(arr[j]?.[0].id3||0);weights.push(arr[j]?.[1]||0);}
  }
  g.setAttribute('skinIndex',new T.Uint16BufferAttribute(ids,4));g.setAttribute('skinWeight',new T.Float32BufferAttribute(weights,4));
  const mat=m.material;mat.side=T.FrontSide;if(mat.normalMap)mat.normalScale.set(.94,.94);
  if(p.count>10000){coatLight(mat);fur=groom(g,mat,skeleton,body);}
  const sk=new T.SkinnedMesh(g,mat);sk.frustumCulled=false;sk.castShadow=p.count>4000;sk.receiveShadow=true;
  body.add(sk);sk.bind(skeleton,body.matrixWorld);
 });
 // Absolute flexion of upper limb, lower limb, pastern and paw through each stride.
 const poses=[
  [[-37,-27,5,33,51,45,25,-10],[-33,-18,2,24,30,37,20,-7],[-58,-42,-35,-18,-5,6,-9,-37],[-54,-60,-68,-47,-21,1,0,-28]],
  [[54,42,11,-18,-39,-28,5,37],[40,33,10,-20,-43,-51,-19,22],[18,8,-4,-26,-60,-88,-88,-48],[3,0,0,-25,-50,-69,-52,-21]]
 ];
 const footTip=new T.Vector3(),v=new T.Vector3();
 function pose(distance,jump,slide,turn){
  const t=distance/5.34,phase=t*2*Math.PI;
  const arch=Math.cos(phase),bounce=Math.cos(phase*2);
  spine.rotation.z=.055*Math.sin(phase)-.095*jump-.09*slide;
  hip.rotation.z=-.112*arch;chest.rotation.z=.125*arch;
  hip.rotation.y=.035*Math.sin(phase+.4);chest.rotation.y=-.038*Math.sin(phase+.4);
  spine.rotation.x=.031*Math.sin(phase-.6);
  head.rotation.x=-spine.rotation.x*.8;
  head.rotation.z=-chest.rotation.z-spine.rotation.z-.105+.034*bounce;
  head.rotation.y=turn*.16;
  for(let i=0;i<4;i++){
   tail[i].rotation.y=.129*Math.sin(phase*.5-i*.49)+.064+.04*turn;
   tail[i].rotation.z=(i===0?-.16:i===1?-.24:i===2?-.25:.18)+.094*Math.cos(phase-i*.65)-.08*jump;
  }
  let low=2;
  for(let i=0;i<4;i++){
   const fore=i>=2,cycle=t+(i%2?.073:0)+1,leg=legs[i],q=poses[+fore];
   let prev=leg[0].parent.rotation.z+spine.rotation.z;
   for(let j=0;j<4;j++){
    let angle=track(cycle,q[j]);
    angle=mix(angle,(fore?[51,44,14,-12]:[-40,-39,-67,-60])[j],jump*.88);
    angle=mix(angle,(fore?[24,65,-32,-5]:[36,-19,-70,-58])[j],slide);
    const a=angle*rad;
    leg[j].rotation.z=a-prev;prev=a;
   }
  }
  // Find the lowest toe or heel after the full articulated transform.
  spine.updateMatrix();
  function localPose(b,parent){
    b.updateMatrix();b.matrixWorld.multiplyMatrices(parent,b.matrix);
    for(const child of b.children)localPose(child,b.matrixWorld);
  }
  localPose(spine,new T.Matrix4());
  for(const leg of legs){
    for(const tip of [-.042,.126]){
      footTip.set(tip,-.059,0).applyMatrix4(leg[3].matrixWorld);
      low=Math.min(low,footTip.y);
    }
  }
  const suspension=.076*Math.max(0,bounce)**1.6;
  body.position.y=-low+.014+suspension*(1-slide)+jump*1.42;
  body.scale.y=1-.23*slide;
  body.rotation.y=Math.PI/2-turn*.19;
  body.rotation.x=turn*.075;
  root.updateMatrixWorld(true);
 }
 pose(0,0,0,0);return {root,pose,bones,fur};
}
