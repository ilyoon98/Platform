// Non-creative GIF encoding and nearest-neighbor preview enlargement only.
const fs=require('fs'),path=require('path');
const frames=JSON.parse(fs.readFileSync(path.join(__dirname,'impact-pixels.tmp.json'),'utf8').replace(/^\uFEFF/,''));
frames.push(Array(256).fill(0xffffff));
// One shared palette from the approved baseline prevents per-frame palette changes.
const counts=new Map(); for(const c of frames[0]) counts.set(c,(counts.get(c)||0)+1);
const palette=[0xffffff,0x260a2b,0x4e265c,0x81518e,0x98639e,0xffdb77,0xffd500,0xffebcf,0xc4a78f];
while(palette.length<256) palette.push(0);
const cache=new Map();
function idx(c){if(cache.has(c)) return cache.get(c);let best=0,d=Infinity;for(let i=0;i<256;i++){let p=palette[i],e=((c>>16)-(p>>16))**2+(((c>>8)&255)-((p>>8)&255))**2+((c&255)-(p&255))**2;if(e<d){d=e;best=i;}}cache.set(c,best);return best;}
function make(scale,name){
 const out=[];const b=(...v)=>out.push(...v),u=n=>b(n&255,n>>8),txt=s=>b(...Buffer.from(s,'ascii'));
 txt('GIF89a');u(16*scale);u(16*scale);b(247,0,0);for(const c of palette)b(c>>16,(c>>8)&255,c&255);
 b(33,255,11);txt('NETSCAPE2.0');b(3,1,0,0,0);
 for(const [fi,frame] of frames.entries()){b(33,249,4,4);u([5,7,9,10,45][fi]);b(0,0,44);u(0);u(0);u(16*scale);u(16*scale);b(0,8);
  const bytes=[];let acc=0,bits=0,count=0;function code(n){acc|=n<<bits;bits+=9;while(bits>=8){bytes.push(acc&255);acc>>>=8;bits-=8;}}
  code(256);for(let y=0;y<16*scale;y++)for(let x=0;x<16*scale;x++){code(idx(frame[Math.floor(y/scale)*16+Math.floor(x/scale)]));if(++count===250){code(256);count=0;}}code(257);if(bits)bytes.push(acc&255);
  for(let p=0;p<bytes.length;p+=255){let sub=bytes.slice(p,p+255);b(sub.length,...sub);}b(0);
 }b(59);fs.writeFileSync(path.join(__dirname,'ProjectileReview/impact',name),Buffer.from(out));
}
make(1,'impact-native.gif');make(12,'preview.gif');


