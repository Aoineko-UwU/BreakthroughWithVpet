// 林灯湖岸量产。通用笔触、控制色与样板共享，地形在世界坐标中先算轮廓，再排岩层和根须。
const {Art,folder,read,slices,R}=require('./pixel.cjs');
const {pen,blossom,block,leaves,ink,plum,wood,coral,amber,honey,milk}=require('./grove.cjs');
const {paint,grade}=require('./finish-grove.cjs');
const assert=require('node:assert/strict'),fx=require('fast-pixelizer');
const dir=folder(0), file=dir+'EnvAtlas_Forest.png', src=read(file);
const save=(a,p)=>a.save(dir+p+'.png');
function fern(a,x,y,n=1){
 const {line,shape}=pen(a);
 for(let i=-2;i<3;i++){
  const s=i<0?-1:1,h=R((14-3*Math.abs(i)+a.rand(4))*n),w=R((i*6+a.rand(4))*n);
  const u=x+w,v=y-h,t=x+R(w*.46),b=y-R(h*.8);
  shape(leaves[1],x-1,y,t-2,b+1,u,v,t+2,b,x+2,y);
  line(leaves[3],x,y,t,b,u,v);line(leaves[4],t,b,u,v);
  for(let j=1;j<6;j++){
   const k=j/6, dx=R(x+w*k),dy=R(y-h*k*(1.65-.65*k)),z=R((6-4*k)*n);
   shape(leaves[j>3?4:2],dx,dy+1,dx+s,dy-z,dx+2*s,dy-1,dx+z*s,dy,dx+s,dy+2);
  }
 }
}
function pennant(a,x,y){
 const {line,rect,shape}=pen(a);
 block(a,x-11,y-7,23,8);block(a,x-7,y-13,15,6,3);
 rect(ink,x-2,y-97,5,84);rect(wood,x-1,y-96,3,83);rect(amber,x+1,y-96,1,82);
 a.oval(x,y-100,5,5,ink);a.oval(x,y-101,4,4,amber);a.oval(x-1,y-102,2,2,milk);
 for(let i of [0,25,69]){rect(plum,x-3,y-94+i,7,4);rect(honey,x-2,y-94+i,5)}
 shape(ink,x+2,y-94,x+18,y-94,x+29,y-90,x+45,y-90,x+20,y-76,x+2,y-66);
 shape('a74346',x+3,y-93,x+16,y-93,x+28,y-89,x+40,y-89,x+3,y-68);
 shape(coral,x+3,y-92,x+17,y-92,x+27,y-88,x+21,y-82,x+3,y-74);
 line(honey,x+3,y-93,x+17,y-93,x+28,y-89,x+41,y-89,x+3,y-68);
 // 旗面以四角星和猫耳剪影呼应营地
 shape(milk,x+7,y-88,x+10,y-86,x+14,y-86,x+17,y-88,x+17,y-82,x+15,y-80,x+9,y-80,x+7,y-82);
 rect(wood,x+10,y-84,1,2);rect(wood,x+14,y-84,1,2);blossom(a,x+22,y-87,honey);
 fern(a,x-11,y,.68);blossom(a,x-8,y-4,coral);
}

// 在原有切片内重画。禁止因单张轮廓变化重新打包，避免影响预制体和分镜。
const {draw}=require('./woodland.cjs');
function atlas(destination){
 const rects=slices(file,src.h),sheet=new Art(src.w,src.h);
 assert.equal(rects.length,28);
 for(const r of rects){
   const k=Number(r.id.split('_')[1]);
   let icon;
   if(k===2){
     const a=new Art(200,192,k*11+51);
     pennant(a,94,186);
     const out=new Art(r.w,r.h);
     out.paste(a,R(r.px*r.w)-94,R((1-r.py)*r.h)-186);
     icon=paint(out,grade);
   }else icon=draw(k,r);
   assert.equal(icon.w,r.w);assert.equal(icon.h,r.h);
   sheet.paste(icon,r.x,r.y);
 }
 const stats=fx.analyzePixelArt({width:sheet.w,height:sheet.h,data:new Uint8ClampedArray(sheet.b)});
 console.log('Atlas',rects.length,'sprites',stats.colors,'colors',stats.orphanPixels,'single pixels');
 sheet.save(destination);
}

assert([undefined,'--preview','--atlas-only'].includes(process.argv[2]),'未知导出选项');
if(process.argv[2]==='--preview'){
 const output=process.argv[3];
 assert(output&&output.startsWith('.codex-work/')&&!output.includes('..')&&output.endsWith('.png'));
 atlas(output);
 process.exit(0);
}
atlas(file);
save(draw(9,{w:37,h:24}),'Forest_09_Shrub_37x24');
if(!process.argv[2])require('./landforms.cjs').build('.');
