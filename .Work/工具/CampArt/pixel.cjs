// Node 22+. All drawings use integer coordinates, top-left origin. No dependencies.
const fs=require('node:fs'), z=require('node:zlib');
const int=n=>{let b=Buffer.alloc(4);b.writeUInt32BE(n);return b};
function chunk(tag,data){let a=Buffer.concat([Buffer.from(tag),data]);return Buffer.concat([int(data.length),a,int(z.crc32(a))])}
function read(file){
 const png=fs.readFileSync(file),w=png.readUInt32BE(16),h=png.readUInt32BE(20),parts=[];
 if(png[24]!==8||png[25]!==6||png[28])throw Error(file);
 for(let i=8;i<png.length;){let n=png.readUInt32BE(i);if(png.toString('ascii',i+4,i+8)==='IDAT')parts.push(png.subarray(i+8,i+8+n));i+=12+n}
 const bytes=z.inflateSync(Buffer.concat(parts)),out=new Art(w,h),arr=out.b;
 for(let y=0,j=0,k=0;y<h;y++){
  const f=bytes[j++];
  for(let x=0;x<w*4;x++,k++){
   let a=x<4?0:arr[k-4],b=y?arr[k-w*4]:0,c=x<4||!y?0:arr[k-w*4-4];
   let pa=Math.abs(b-c),pb=Math.abs(a-c),pc=Math.abs(a+b-2*c);
   arr[k]=(bytes[j++]+[0,a,b,(a+b)>>1,pa<=pb&&pa<=pc?a:pb<=pc?b:c][f])&255;
  }
 }
 return out;
}
const R=Math.round;
const cache=new Map();
const rgba=c=>{if(typeof c==='number')return c;if(!cache.has(c))cache.set(c,parseInt(c.length===6?c+'ff':c,16));return cache.get(c)};
function mix(a,b,t){
 let res=0;t=Math.min(1,Math.max(0,t));
 for(let s=24;s>=0;s-=8)res=res*256+R(((rgba(a)>>>s)&255)*(1-t)+((rgba(b)>>>s)&255)*t);
 return res;
}
class Art{
 constructor(w,h,seed=518){this.w=w;this.h=h;this.b=Buffer.alloc(w*h*4);this.seed=seed}
 rand(n){this.seed=(Math.imul(this.seed,1664525)+1013904223)>>>0;return Math.floor(this.seed*n/4294967296)}
 get(x,y){return x<0||y<0||x>=this.w||y>=this.h?0:this.b.readUInt32BE(4*(y*this.w+x))}
 p(x,y,c){x=R(x);y=R(y);if(this.wrap)x=(x%this.w+this.w)%this.w;if(x>=0&&y>=0&&x<this.w&&y<this.h)this.b.writeUInt32BE(rgba(c),4*(y*this.w+x))}
 box(x,y,w,h,c){for(let j=0;j<R(h);j++)for(let i=0;i<R(w);i++)this.p(x+i,y+j,c)}
 l(x,y,u,v,c){let n=Math.max(1,Math.abs(u-x),Math.abs(v-y));for(let i=0;i<=n;i++)this.p(x+(u-x)*i/n,y+(v-y)*i/n,c)}
 oval(x,y,rx,ry,c){ry=R(ry);for(let j=-ry;j<=ry;j++){let dx=R(rx*Math.sqrt(1-(j/(ry||1))**2));this.box(x-dx,y+j,2*dx+1,1,c)}}
 poly(p,c){
  for(let y=0;y<this.h;y++){
   let xs=[];for(let i=0;i<p.length;i+=2){let a=p[i],b=p[i+1],d=p[(i+2)%p.length],e=p[(i+3)%p.length];if((b>y)!=(e>y))xs.push(a+(d-a)*(y-b)/(e-b))}
   xs.sort((a,b)=>a-b);for(let j=0;j<xs.length;j+=2)this.box(R(xs[j]),y,R(xs[j+1])-R(xs[j])+1,1,c)
  }
 }
 paste(a,x=0,y=0,w=a.w,h=a.h){for(let j=0;j<h;j++)for(let i=0;i<w;i++){let c=a.get(Math.floor(i*a.w/w),Math.floor(j*a.h/h));if(c&255)this.p(x+i,y+j,c)}}
 scaled(w,h){let out=new Art(w,h);out.paste(this,0,0,w,h);return out}
 save(file){
  const rows=[];for(let i=0;i<this.h;i++)rows.push(Buffer.from([0]),this.b.subarray(4*i*this.w,4*(i+1)*this.w));
  fs.writeFileSync(file,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([int(this.w),int(this.h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(Buffer.concat(rows),{level:9})),chunk('IEND',Buffer.alloc(0))]));
 }
}
function slices(file,h){
 const s=fs.readFileSync(file+'.meta','utf8');
 return [...s.matchAll(/      name: (.+)\r?\n      rect:\s*serializedVersion: \d+\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)\s+alignment: (\d+)\s+pivot: \{x: ([^,]+), y: ([^}]+)}/g)].map(m=>({id:m[1].trim(),x:+m[2],y:h-m[3]-m[5],w:+m[4],h:+m[5],px:+m[7],py:+m[8]}))
}
const themes=['Forest','Desert','Mountain','Winter'];
const folder=i=>'Assets/Textures/Map/0'+(i+1)+' '+themes[i]+'/';
module.exports={Art,read,slices,rgba,themes,folder,mix,R};
