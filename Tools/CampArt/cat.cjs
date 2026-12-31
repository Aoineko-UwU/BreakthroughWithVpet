// 40 × 40 原生像素。所有表情共享同一条发际、两颊和下颌。
const {Art}=require('./pixel.cjs');
const swatches={
  k:'402033',p:'86364a',r:'b64e46',u:'df6846',o:'fa9557',b:'ffbb77',l:'ffdd99',f:'fff2cf',
  s:'fff0d7',t:'ffcca5',h:'ff977d',w:'fffcf1',a:'8f401d',e:'e78819',y:'ffce3c',z:'ffed83',
  c:'ff7475',d:'eb534f',m:'566778',v:'9bb6ae',n:'f4e6ac',q:'ffb898'
};
const colors=Object.values(swatches);
// 从上到下依次为呆毛和耳朵、发饰与刘海、两侧鬓发、下颌和衣领
const base=[
 '..................kkkkk.................',
 '................kkbbbbokk...............',
 '...............kllloooobok..............',
 '....kkk.........kkkkrrobbk.......kkk....',
 '...kbbbkkk.........kkkrobk....kkkbbbk...',
 '...kblbbbbkk...kkkkkkkkobk..kkbbbblbk...',
 '...kbroubbbbkkkbbbbbbbkkkkkkbbbbuorbk...',
 '...kbruuobbkbbbbbbbbbbbbbbkkbbbouurbk...',
 '...kbruooukbbbbbbbbbbbbbbbbbkkuoourbk...',
 '...kbrkddbbbbbbbbbbbbbbbbbbbbbkdkurbk...',
 '...kbrkwfbbbbbbbbbbbbbbbbbbbbbbfkfrbk...',
 '...korokbllbbbbbllbbbbbbbbbbbllkowrok...',
 '...kofobkffflbllfflllbbbbbllffkooffok...',
 '...kofoobkfflblllbllbbbbllllflobobfok...',
 '....kkobbbllbbblbbbobbbbbooobbboobkk....',
 '....kkobbbbbboobbbbobbbbobooobbobokk....',
 '....klkkkbbbookbbbboobbbobbooobboolk....',
 '....kkyzykkbookbbbborbbbrobbboobobbk....',
 '...kyykykyykokobbbookbbborobboobobbbk...',
 '...kyzaaazykkobbbbookobbbkrbooobobbbk...',
 '...kkyaeaykokobbooktkobbbskkoooobkblk...',
 '..kkyzaaazykkbookkttkoboosstkroroboblk..',
 '..kkyykykyykbokkttsskookkssttkktkobblk..',
 '..kbkkyzykkkkkttsssskkkttsssssskobbbbk..',
 '..kbbbboookttsssssssssssssssssskobbbbk..',
 '.kbbboboooksssssssssssssssssssskobbbbbk.',
 '.koobbbbooksssssssssssssssssssskobobook.',
 '..kkobboooksssssssssssssssssssskooookk..',
 '...kobooooksqqqsssssssssssssqqqkoouok...',
 '..kbooouuokthqhssssssssssssshqhkoouobk..',
 '..koooruurktsssssssssssssssssstkourook..',
 '.kboooprrruktsssssssssssssssstkrurroobk.',
 '.kookoprrprrkktsssssssssssstkkrpuookook.',
 '.kk.kouuuuprrukktsssssssstkkrrppuuok.kk.',
 '....kruurrprrkffkktsssstkkkrrprruurk....',
 '.....krrrpppkfwwffkkkkkkwwfkppprrrk.....',
 '......kkkppkfwffvvkrrkvvffwfkppkkk......',
 '.........kkffvvmnnnyynnnmvvffkk.........',
 '..........kfvvmkznyyyynzkmvvfk..........',
 '.........kffvmkkynnkknnykkmvffk.........',
];
function tutor(mood){
 const out=new Art(40,40);
 function stamp(x,y,lines,mirror=false){
   lines.forEach((row,v)=>[...row].forEach((c,u)=>{
     if(c!=='.')out.p(x+(mirror?row.length-1-u:u),y+v,swatches[c]);
   }));
 }
 stamp(0,0,base);
 const eyes=lines=>{stamp(11,22,lines);stamp(24,22,lines,true)};
 if(mood==='Joy'){
   eyes(['........','........','...kkkk.','..kkkkkk','.kk....k','kk......']);
   stamp(18,29,['pkkkkp','kfwddk','.pccp.','..pp..']);
 }else if(mood==='Shock'){
   eyes(['..ppp...','..kkkk..','.kwwwwk.','.kwpawwk','.kwakewk','.kweeywk','..wwwwk.']);
   // 惊呼保留上唇、暗口腔和一条短舌尖，避免上下对称的菱形。
   stamp(19,29,['.pp.','pkkp','pccp','.pp.']);
 }else if(mood==='Sleep'){
   eyes(['........','........','........','........','k.....k.','.kkkkk..']);
   // 困倦时嘴巴自然合上，嘴角略抬，留出下颌处的肤色。
   stamp(19,30,['p...p','.ppp.']);
   stamp(27,0,['kkkkk','...kk','..kk.','.kk..','kkkkk']);
 }else if(mood==='Wry'){
   eyes(['.pp.....','...ppp..','........','kkkkkkkk','.kwakky.','.kweeyy.','..wyyyp.']);
   stamp(18,30,['.....p','.pppp.']);stamp(33,19,['.p.','pfp','pwp','.p.']);
 }else{
   eyes(['........','..kkkkk.','kkkkkkkk','.wkwakkw','.wkakeyw','.wkeyyyw','..wzyyp.']);
   stamp(18,30,['p....p','.kkkk.']);
 }
 return out;
}
module.exports={tutor,colors};
