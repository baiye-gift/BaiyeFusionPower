// Vector parts in SCML hundredths of a tile. All paths are local to the machine.
const {Resvg}=require('@resvg/resvg-js'), fs=require('fs'), path=require('path');
const dir=process.argv[2], id=path.basename(dir), parts=[];
const rim='#171622',cold='#64eafa',hot='#ff8b54',purple='#c191ff',gold='#ffd465',mint='#68efc7';
let defs='<defs>';
for(const [key,palette] of Object.entries({iron:['#393645','#777689','#dddce7','#898a99','#494457','#252332'],brass:['#6c3422','#df8342','#ffeab5','#f29c53','#a45023','#56372d'],blue:['#243555','#5694be','#b6f9ff','#579eb1','#315274','#19253d']})){
 defs+='<linearGradient id="'+key+'">'+palette.map((c,i)=>'<stop offset="'+i/5+'" stop-color="'+c+'"/>').join('')+'</linearGradient>';
}
defs+='</defs>';
const g=(x,y,body,r=0)=>'<g transform="translate('+x+' '+y+') rotate('+r+')">'+body+'</g>';
const box=(x,y,w,h,r,fill,stroke=rim,b=2)=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+fill+'" stroke="'+stroke+'" stroke-width="'+b+'"/>';
const circle=(r,c,b=rim,w=2)=>'<circle r="'+r+'" fill="'+c+'" stroke="'+b+'" stroke-width="'+w+'"/>';
const line=(d,c,w)=>'<path d="'+d+'" fill="none" stroke="'+c+'" stroke-width="'+w+'" stroke-linecap="round" stroke-linejoin="round"/>';
function svg(w,h,content,scale=2){
 return new Resvg('<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="'+w*scale+'" height="'+h*scale+'" viewBox="0 0 '+w+' '+h+'">'+defs+content+'</svg>').render().asPng();
}
const steel='url(#iron)',cu='url(#brass)',glass='url(#blue)';
function part(name,w,h,x,y,art,move='fixed'){
 fs.writeFileSync(path.join(dir,name+'_0.png'),svg(w,h,g(w/2,h/2,art)));
 parts.push({name,w,h,x,y,move});
}
function coupler(col,out=false){
 return box(-15,-17,30,34,5,steel)+box(-17,-13,34,6,2,cu)+box(-17,8,34,6,2,steel)+
 circle(12,'#2c3545')+circle(8,'#131d2a',col,2)+g(0,0,line('M-4 -2L0 2L4 -2',col,2.6),out?180:0);
}
function pipe(d,c){
 return line(d,rim,19)+line(d,'#575168',14)+line(d,c,8)+line(d,'#fff1d9',1.4);
}
function cap(name,x,y,col,out=false){part(name,38,40,x,y,coupler(col,out))}
function cooling(x,y){
 part('manifold',164,106,x,y-22,pipe('M-50 48V-26H-16V47',cold)+pipe('M50 48V-26H16V47',hot)+[-50,-16,16,50].map(x=>g(x,43,box(-13,-8,26,15,4,steel)+box(-11,-6,22,5,2,cu))).join('')+g(-50,-28,coupler(cold))+g(50,-28,coupler(hot,true)));
}
let badge='';
if(id.endsWith('separator')){
 for(const i of [-1,1]){
  let rotor=circle(25,steel)+circle(21,'#1b2834')+circle(18,glass);
  for(let j=0;j<6;j++)rotor+=g(0,0,line('M3 -6Q12 -9 7 -16',j%2?cold:'#e1fbff',3.3),j*60);
  rotor+=circle(7,cu)+circle(3,rim);
  part(i<0?'brinerotor':'waterrotor',54,54,i*78,191,rotor,i<0?'forward':'reverse');
  part(i<0?'saltbin':'libin',58,35,i*60,47,box(-27,-15,54,30,5,steel)+box(-21,-11,42,22,3,rim)+
   [-12,0,12].map((x,j)=>g(x,j===1?-2:3,box(-5,-5,10,10,1,i<0?'#f3e6d7':'#98cce0','#5d6575',1),i*25)).join('')+box(-24,8,48,6,2,cu));
 }
 cap('feed',-110,41,mint);cap('water',110,41,cold,true);cap('deuterium',113,130,cold,true);
 badge=g(-8,0,circle(8,glass))+g(8,0,circle(8,glass));
}else if(id.endsWith('breeder')){
 part('branches',150,126,-46,201,pipe('M-8 51H-40V-24H-51V-34',purple)+pipe('M14 46V-13H45V-32',gold)+g(-9,51,box(-7,-11,15,22,3,steel))+g(14,47,box(-11,-6,22,12,3,steel))+g(-51,-30,coupler(purple,true))+g(45,-30,coupler(gold,true)));
 part('startfeed',72,48,-85,133,pipe('M-20 0H24V14',cold)+g(-19,0,coupler(cold)));cap('hydrogen',101,40,hot,true);
 part('pulse',30,26,0,126,line('M-10 5L0 -4L10 5',mint,4),'pulse');
 badge=line('M-10 7L0 0L10 7M-10 -2L0 -9L10 -2',mint,4);
}else if(id.endsWith('reactor')){
 cooling(-50,320);
 cap('deuterium',0,41,cold);cap('tritium',100,41,purple);cap('helium',196,41,gold,true);
 badge=circle(11,glass)+circle(7,'#233658',cold,3)+circle(2,'white','white',1);
}else{
 cooling(0,322);cap('helium',-147,51,gold);
 part('carbonbox',66,48,147,47,box(-31,-22,62,44,6,steel)+box(-26,-16,52,33,4,rim)+box(-21,-12,42,17,3,'#323142','#777989')+box(-26,9,52,6,2,cu));
 part('iris',112,112,0,154,[0,120,240].map(r=>g(0,0,line('M0 -47 Q19 -31 0 -6',hot,9)+line('M0 -47 Q19 -31 0 -6','#fff7c2',3),r)).join('')+circle(8,'#fff6ca',hot,3),'iris');
 badge=[0,120,240].map(r=>g(0,0,g(0,-7,circle(6,cu)),r)).join('');
}
const icon=fs.readFileSync(path.join(dir,'ui_0.png')).toString('base64');
const ui='<image x="0" y="0" width="128" height="128" xlink:href="data:image/png;base64,'+icon+'"/>'+g(106,105,circle(19,'#182031','#9daab6',2)+badge);
fs.writeFileSync(path.join(dir,'ui_0.png'),svg(128,128,ui,1));
process.stdout.write(JSON.stringify(parts));

