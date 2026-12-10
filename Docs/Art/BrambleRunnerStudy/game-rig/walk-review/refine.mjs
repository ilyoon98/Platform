import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {pathToFileURL,fileURLToPath} from 'node:url';
const base=path.dirname(fileURLToPath(import.meta.url));
const skill=process.env.PIXELCORE_DIR||path.join(os.homedir(),'.agents/skills/pixelcore');
const {decodePNG,encodePNG}=await import(pathToFileURL(path.join(skill,'scripts/lib/png.mjs')));
const {drawDisplayList}=await import(pathToFileURL(path.join(skill,'assets/engine/anim/rig.js')));
const dest=path.join(base,'refined');fs.mkdirSync(dest,{recursive:true});
const ink=0x39172b, bark=0x8f3e38, shade=0x67302f, claw=0xffe9c1;
// Four ankle paths, far hind, far fore, near hind and near fore (x,y,kneeX).
const poses=[
 [[12,25,10],[16,29,17],[6,29,5],[24,25,20]],
 [[12,27,10],[17,28,17],[6,29,5],[22,29,22]],
 [[10,25,11],[22,26,20],[7,29,7],[18,29,17]],
 [[6,26,7],[17,25,18],[11,29,9],[22,29,21]],
 [[6,29,6],[17,27,18],[11,27,10],[21,29,20]],
 [[6,29,7],[17,29,17],[10,26,11],[23,25,20]]
];
for(let k=0;k<6;k++){
 const src=decodePNG(fs.readFileSync(path.join(base,'walk_0'+k+'.png')));
 const data=Buffer.alloc(32*32*4);
 const batch={rect(x,y,w,h,c){for(let j=y;j<y+h;j++)for(let i=x;i<x+w;i++){const n=(j*32+i)*4;data[n]=c>>16;data[n+1]=c>>8;data[n+2]=c;data[n+3]=255;}}};
 function dot(x,y,c){drawDisplayList(batch,{n:1,rx:[x],ry:[y],rw:[1],rh:[1],key:[0]},0,0,[c]);}
 function leg(index){
 const [fx,fy,kx]=poses[k][index],front=index%2===1,far=index<2;
 const hx=front?(far?17:21):(far?11:8),hy=21,ky=Math.min(25,fy-2);
 for(let y=hy;y<fy;y++){
 const t=y<=ky?(y-hy)/(ky-hy):(y-ky)/(fy-ky);
 const cx=Math.round(y<=ky?hx+(kx-hx)*t:kx+(fx-kx)*t);
 dot(cx-1,y,ink);dot(cx,y,far?shade:bark);dot(cx+1,y,ink);
 }
 dot(fx-1,fy,ink);dot(fx,fy,far?shade:bark);dot(fx+1,fy,claw);dot(fx+2,fy,ink);
 }
 leg(0);leg(1);leg(2);leg(3);
 for(let y=0;y<23;y++)for(let x=0;x<32;x++){
 const n=(y*32+x)*4,p=src.data;if(p[n+3])dot(x,y,(p[n]<<16)|(p[n+1]<<8)|p[n+2]);
 }
 fs.writeFileSync(path.join(dest,'walk_0'+k+'.png'),encodePNG({width:32,height:32,data}));
}
