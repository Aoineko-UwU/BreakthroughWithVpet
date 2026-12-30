const {Art,read,slices,themes,folder,R}=require('./pixel.cjs');
const prop=require('./props.cjs');
function atlas(i){
 const path=folder(i)+'EnvAtlas_'+themes[i]+'.png',src=read(path);
 const out=new Art(src.w,src.h),list=slices(path,src.h);
 if(list.length!==28)throw Error(path);
 for(let [k,q] of list.entries()){
  let name=q.id.split('_').pop(),upper=q.py>.5,base=Math.max(1,R((upper?1-q.py:q.py)*q.h)),sw=q.w-4,sh=q.h-base-2;
  let a=prop(name,Math.max(12,R(sw/3)),Math.max(12,R(sh/3)),i,k+100*i+1);
  out.paste(a,q.x+2,q.y+(upper?base:2),sw,sh)
 }
 return out
}
module.exports=atlas;
