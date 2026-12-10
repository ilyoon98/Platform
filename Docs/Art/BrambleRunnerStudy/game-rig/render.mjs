import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import {pathToFileURL,fileURLToPath} from 'node:url';
const here=path.dirname(fileURLToPath(import.meta.url));
const skill=process.env.PIXELCORE_DIR || path.join(os.homedir(),'.agents/skills/pixelcore');
const {drawDisplayList}=await import(pathToFileURL(path.join(skill,'assets/engine/anim/rig.js')));
const {decodePNG,encodePNG}=await import(pathToFileURL(path.join(skill,'scripts/lib/png.mjs')));
const read=p=>decodePNG(fs.readFileSync(path.resolve(here,p)));
const dog=read('../idle-32.png');
const courier='../'.repeat(4)+'Assets/ForestCourierArt/CourierSDV01/Bodies/';
const prone=read(courier+'death/sd_death_06.png'), hurt=read(courier+'hit/sd_hit_01.png');
const ink=0x39172b, cream=0xffe9c1;
const states=['idle','walk','attack','hit','pin','resist','defeat'];
function color(img,x,y){
 x=Math.floor(x);y=Math.floor(y);
 if(x<0||x>=img.width||y<0||y>=img.height)return null;
 const i=(y*img.width+x)*4,p=img.data;
 return p[i+3]<128?null:(p[i]<<16)|(p[i+1]<<8)|p[i+2];
}
function raster(w,h){
 const rgba=Buffer.alloc(w*h*4);
 const batch={rect(x,y,r,b,c){
 for(let j=y;j<y+b;j++)for(let i=x;i<x+r;i++){
 if(i<0||j<0||i>=w||j>=h)continue;
 const n=4*(j*w+i);rgba[n]=c>>16;rgba[n+1]=c>>8;rgba[n+2]=c;rgba[n+3]=255;
 }}};
 // Pixelcore display lists use horizontal, solid-colour runs.
 function layer(sample){
 const list={n:0,rx:[],ry:[],rw:[],rh:[],key:[]},colors=[];
 for(let y=0;y<h;y++)for(let x=0;x<w;){
 let end=x+1,c=sample(x,y);
 while(end<w&&sample(end,y)===c)end++;
 if(c!=null){list.rx.push(x);list.ry.push(y);list.rw.push(end-x);list.rh.push(1);list.key.push(colors.length);colors.push(c);list.n++;}
 x=end;
 }
 drawDisplayList(batch,list,0,0,colors);
 }
 return {width:w,height:h,data:rgba,layer};
}
const cycle=[0,.55,1,.55,0,-.55,-1,-.55];
function drawCourier(frame,state,k){
 const push=state==='resist'?[0,1,2,4,4,2,1,0][k]:0;
 const pain=state==='defeat'&&[2,3,6].includes(k)?1:0;
 if(state==='defeat'){
 // Turn the hit pose onto its back. Original face, ears, scarf, bag and boots stay registered.
 frame.layer((x,y)=>{const u=476-(x-26)*4.65,v=519+(y-62)*4.65;return u>=244?color(prone,u,v):null;});
 frame.layer((x,y)=>{const u=246+(48-y-pain)*5.4,v=316-(x-70)*5.4;return v<316 && u<405?color(hurt,u,v):null;});
 }else{
 frame.layer((x,y)=>color(prone,476-(x-29)*4.65,519+(y-62+Math.round(push*Math.max(0,Math.min(1,(x-65)/25))))*4.65));
 if(push){
 // Back-facing palm and sleeve meeting the muzzle.
 frame.layer((x,y)=>{
 const t=(83-x)/15;if(t<0||t>1)return null;
 const d=y-(53-t*(10+push));if(Math.abs(d)>3)return null;
 return Math.abs(d)>2?0x2a1e2c:t>.75?0xf3cfaf:0x33494b;
 });
 }
 }
}
function drawDog(frame,state,k,solo){
 const s=solo?1:1.65,originX=solo?0:state==='defeat'?14:23,originY=solo?0:state==='defeat'?3:0;
 const bite=[0,.35,1,1,.62,.18,1,.60][k];
 const strike=[0,-1,-2,-1,4,5,2,0][k], hit=[0,1,3,3,2,1,0,0][k];
 const push=state==='resist'?[0,1,2,3,3,2,1,0][k]:0;
 const nod=state==='defeat'?.50+.24*bite:solo?0:.24-.048*push;
 const gap=state==='defeat'?Math.round(3*(1-bite)):0;
 const drop=state==='idle'||state==='pin'?[0,0,1,1,1,0,0,0][k]:0;
 // Sample the authored pose in local coordinates; rotating head includes horn, eye, and jaw.
 const floor=29,angle=nod-(state==='hit'?hit*.075:0);
 function part(x,y){
 if(y>=23&&x>=3)return 'legs';
 if((x>=19&&y<=20)||(y<=13&&x>=13))return 'head';
 return 'body';
 }
 function sample(layer,x,y){
 let u=(x-originX)/s,v=(y-originY)/s;
 if(state==='hit'){u+=Math.round(hit*.5);v+=Math.round(hit*.65);}
 if(state==='defeat')v-=Math.round(5*Math.max(0,Math.min(1,(u-10)/12)));
 if(layer==='legs'){
 const front=u>=19,near=u<9||u>=19,weight=Math.min(1,Math.max(0,(v-22)/5));
 if(state==='walk'){u-=Math.round(weight*cycle[k]*(near?2:-2));v+=Math.round(weight*Math.max(0,cycle[(k+2)%8]*(near?1:-1))*2);}
 if(front&&(state==='attack'||state==='hit')){const swing=state==='attack'?strike:hit;u-=Math.round(weight*swing);v+=Math.round(weight*Math.max(0,swing)*.65);}
 }else{
 v-=drop;
 if(layer==='head'){
 const dx=u-19,dy=v-17;
 u=19+dx*Math.cos(angle)+dy*Math.sin(angle);
 v=17-dx*Math.sin(angle)+dy*Math.cos(angle);
 if(gap&&u>=24&&u<=30&&v>=18){
 const extension=Math.min(1,(u-24)/4)*gap;
 if(v<18+extension)return v>=18.2&&v<19.1&&u>=27&&u<28.2?cream:ink;
 v-=extension;
 }
 }
 }
 const a=Math.floor(u+.001),b=Math.floor(v+.001);
 return part(a,b)===layer?color(dog,a,b):null;
 }
 for(const item of ['legs','body','head'])frame.layer((x,y)=>sample(item,x,y));
}
for(const [index,state] of states.entries()){
 const solo=index<4;
 for(let k=0;k<8;k++){
 const frame=raster(solo?32:128,solo?32:80);
 if(!solo)drawCourier(frame,state,k);
 drawDog(frame,state,k,solo);
 const dir=path.join(here,'frames',state);fs.mkdirSync(dir,{recursive:true});
 fs.writeFileSync(path.join(dir,k+'.png'),encodePNG(frame));
 }
}



