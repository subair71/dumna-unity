import * as T from 'three';

// Each tuft is attached to the same skinning palette as the coat beneath it.
export function groom(geometry,base,skeleton,body){
 let seed=40731;
 const rnd=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
 const {position:p,normal:n,uv,skinIndex:si,skinWeight:sw}=geometry.attributes;
 const index=geometry.index.array;
 const N=20500,points=new Float32Array(N*9),normals=new Float32Array(N*9),colors=new Float32Array(N*9),uvs=new Float32Array(N*6),indices=new Uint16Array(N*12),weights=new Float32Array(N*12);
 const v=()=>new T.Vector3(),a=v(),b=v(),c=v(),root=v(),normal=v(),dir=v(),side=v(),tmp=v(),end=v();
 const areas=new Float32Array(index.length/3);
 let sum=0;
 for(let i=0;i<areas.length;i++){
  a.fromBufferAttribute(p,index[i*3]);b.fromBufferAttribute(p,index[i*3+1]);c.fromBufferAttribute(p,index[i*3+2]);
  const area=b.sub(a).cross(c.sub(a)).length();
  sum+=area*(a.x<-.35?1.45:1)*(a.y<.18?.3:1);areas[i]=sum;
 }
 for(let i=0;i<N;i++){
  let lo=0,hi=areas.length-1,goal=rnd()*sum;while(lo<hi){const mid=(lo+hi)>>1;if(areas[mid]<goal)lo=mid+1;else hi=mid;}
  let tri=lo*3,s=Math.sqrt(rnd()),t=rnd(),w=[1-s,s*(1-t),s*t];
  root.set(0,0,0);normal.set(0,0,0);
  let u=0,z=0,best=0;
  for(let j=0;j<3;j++){
    const k=index[tri+j];root.addScaledVector(tmp.fromBufferAttribute(p,k),w[j]);normal.addScaledVector(tmp.fromBufferAttribute(n,k),w[j]);
    u+=w[j]*uv.getX(k);z+=w[j]*uv.getY(k);if(w[j]>w[best])best=j;
  }
  normal.normalize();
  const k=index[tri+best],brow=root.x>.935,leg=root.y<.45,cheek=root.x>.7&&root.y<1.03;
  const len=(brow?.009:cheek?.048:leg?.018:.032)*(.53+rnd()*.72);
  dir.set(leg?-.15:-1,leg?-1:-.37-.55*Math.abs(normal.z),.18*(rnd()-.5));
  dir.addScaledVector(normal,-dir.dot(normal)).normalize().addScaledVector(normal,.26+.32*rnd()).normalize();
  side.crossVectors(dir,normal).normalize().applyAxisAngle(dir,rnd()*Math.PI).multiplyScalar(.0016+rnd()*.0024);
  end.copy(root).addScaledVector(dir,len);
  const light=.72+rnd()*.53;
  for(let j=0;j<3;j++){
   const vtx=i*3+j;
   if(j===2)tmp.copy(end);else tmp.copy(root).addScaledVector(side,j===0?-1:1).addScaledVector(normal,-.001);
   tmp.toArray(points,vtx*3);normal.toArray(normals,vtx*3);
   const f=light*(j===2?1.37:.85);colors.set([f,f*.98,f*.95],vtx*3);
   uvs.set([u,z],vtx*2);for(let m=0;m<4;m++){indices[vtx*4+m]=si.array[4*k+m];weights[vtx*4+m]=sw.array[4*k+m];}
  }
 }
 const g=new T.BufferGeometry();
 for(const [name,data,width] of [['position',points,3],['normal',normals,3],['color',colors,3],['uv',uvs,2],['skinIndex',indices,4],['skinWeight',weights,4]])g.setAttribute(name,new T.BufferAttribute(data,width));
 const m=new T.MeshLambertMaterial({map:base.map,vertexColors:true,side:T.DoubleSide});
 m.onBeforeCompile=sh=>{sh.fragmentShader=sh.fragmentShader.replace('#include <opaque_fragment>',`
  float edge=pow(1.-abs(dot(normalize(vNormal),normalize(vViewPosition))),3.);
  outgoingLight+=edge*vec3(.27,.139,.046);
  #include <opaque_fragment>`)};
 const coat=new T.SkinnedMesh(g,m);coat.frustumCulled=false;coat.receiveShadow=true;body.add(coat);coat.bind(skeleton,body.matrixWorld);
 return coat;
}

export function coatLight(mat){
 mat.roughness=.84;
 mat.onBeforeCompile=sh=>{
 sh.vertexShader='varying vec3 vGroom;\n'+sh.vertexShader.replace('#include <begin_vertex>','#include <begin_vertex>\nvGroom=position;');
 sh.fragmentShader='varying vec3 vGroom;\n'+sh.fragmentShader.replace('#include <map_fragment>',`
 #include <map_fragment>
 float grain=fract(sin(dot(floor(vGroom*vec3(149.,440.,406.)),vec3(14.1,78.23,39.63)))*13757.467);
 float fur=sin(1020.*vGroom.z+112.*vGroom.y+6.*sin(28.*vGroom.x+16.*vGroom.y));
 diffuseColor.rgb*=vec3(1.04,.895,.78)*(.94+.13*grain+.041*fur);
 `).replace('#include <opaque_fragment>',`
 float velvet=pow(1.-max(0.,dot(normalize(vNormal),normalize(vViewPosition))),3.5);
 outgoingLight+=vec3(.35,.165,.048)*velvet*(.30+.70*smoothstep(-.4,.4,vNormal.y));
 #include <opaque_fragment>`);
 };
}
