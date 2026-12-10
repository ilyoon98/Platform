import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import {fileURLToPath,pathToFileURL} from 'node:url';
const here=path.dirname(fileURLToPath(import.meta.url));
const skill=process.env.PIXELCORE_DIR || path.join(os.homedir(),'.agents/skills/pixelcore');
const {drawDisplayList}=await import(pathToFileURL(path.join(skill,'assets/engine/anim/rig.js')));
const {decodePNG,encodePNG}=await import(pathToFileURL(path.join(skill,'scripts/lib/png.mjs')));
const dest=path.join(here,'paw-review');
fs.mkdirSync(dest,{recursive:true});
// Only the free forepaw draws inward in swing. The original stance feet keep their ground contacts.
const swing=new Map([[0,{left:21,top:24}],[2,{left:21,top:25}],[5,{left:22,top:24}]]);
for(let i=0;i<6;i++){
 const name='walk_0'+i+'.png';
 const {width,height,data}=decodePNG(fs.readFileSync(path.join(here,name)));
 const out=Buffer.alloc(data.length), list={n:0,rx:[],ry:[],rw:[],rh:[],key:[]},colors=[],zone=swing.get(i);
 for(let y=0;y<height;y++)for(let x=0;x<width;x++){
 const n=4*(y*width+x);if(!data[n+3])continue;
 const shift=zone&&x>=zone.left&&y>=zone.top?1:0;
 list.rx.push(x-shift);list.ry.push(y);list.rw.push(1);list.rh.push(1);list.key.push(list.n++);
 colors.push((data[n]<<16)|(data[n+1]<<8)|data[n+2]);
 }
 drawDisplayList({rect(x,y,w,h,c){const p=4*(y*width+x);out[p]=c>>16;out[p+1]=c>>8;out[p+2]=c;out[p+3]=255;}},list,0,0,colors);
 fs.writeFileSync(path.join(dest,name),encodePNG({width,height,data:out}));
}
