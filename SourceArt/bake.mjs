import fs from 'node:fs';
import * as T from 'three';
globalThis.window=globalThis.self=globalThis;
globalThis.createImageBitmap=async blob=>({width:64,height:64});
const data=fs.readFileSync('SourceArt/tiger.glb'),sz=data.readUInt32LE(12),doc=JSON.parse(data.subarray(20,20+sz));
const dest='Assets/Resources/Wild/';
for(const [i,im] of doc.images.entries()){
 let view=doc.bufferViews[im.bufferView],off=28+sz+(view.byteOffset||0);
 fs.writeFileSync(dest+(i===0?'CoatNormal':'Skin'+i)+'.png',data.subarray(off,off+view.byteLength));
}
window.media={tiger:data.toString('base64')};
const {tiger}=await import('./bakecat.mjs');
let cat=await tiger();
let output=[],int=i=>{let b=Buffer.alloc(4);b.writeInt32LE(i);output.push(b)},floats=a=>output.push(Buffer.from(Float32Array.from(a).buffer));
int(4301);int(cat.bones.length);
for(let b of cat.bones){int(cat.bones.indexOf(b.parent));floats(b.position.toArray())}
let groups={};
cat.root.traverse(o=>{
 if(!o.isSkinnedMesh)return;
 let ix=o===cat.fur?7:doc.textures[doc.materials.find(m=>m.name.replace(/[.]/g,'')===o.material.name.replace(/[.]/g,'')).pbrMetallicRoughness.baseColorTexture.index].source;
 (groups[ix]??=[]).push(o.geometry)
});
int(Object.keys(groups).length);
for(let [key,list] of Object.entries(groups)){
 let verts=[],ids=[],start=0;
 for(let g of list){
  const {position:p,normal:n,uv:u,skinIndex:b,skinWeight:w}=g.attributes;
  for(let j=0;j<p.count;j++){
   verts.push(p.getX(j),p.getY(j),p.getZ(j),n.getX(j),n.getY(j),n.getZ(j),u?.getX(j)||0,1-(u?.getY(j)||0),...b.array.slice(j*4,j*4+4),...w.array.slice(j*4,j*4+4))
  }
  for(let j=0;j<(g.index?g.index.count:p.count);j+=3){
   for(let k of [0,1,2])ids.push(start+(g.index?g.index.getX(j+k):j+k));
  }start+=p.count;
 }
 console.log(key,start,ids.length/3);int(+key);int(start);floats(verts);int(ids.length);output.push(Buffer.from(Int32Array.from(ids).buffer));
}
// Two stride periods preserve the slower tail cycle.
int(96);
for(let state=0;state<3;state++)for(let j=0;j<96;j++){
 cat.pose(10.68*j/96,+(state===1),+(state===2),0);
 floats([cat.root.children[0].position.y,...cat.bones.flatMap(b=>b.quaternion.toArray())]);
}
fs.writeFileSync(dest+'Bengal.bytes',Buffer.concat(output));
