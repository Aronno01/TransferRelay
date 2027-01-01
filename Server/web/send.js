'use strict';
window.addEventListener("hashchange",()=>{if(location.hash)location.reload()});
const token=location.hash.slice(1);
history.replaceState(null,'','/');
const files=[], MiB=1048576;
let chunk,busy=false;
function size(n){
 if(n<MiB)return n.toLocaleString()+' B';
 let unit=0,value=n/MiB;
 while(value>=1024&&unit<3){value/=1024;unit++}
 return value.toFixed(2)+' '+['MiB','GiB','TiB','PiB'][unit];
}
async function api(url,body=null,headers={}){
 const r=await fetch('/'+url,{method:'POST',body,headers:{Authorization:'Bearer '+token,...headers}});
 if(!r.ok)throw Object.assign(new Error(await r.text()),{status:r.status});
 return r.json();
}
async function pair(){
 try{
 const data=await api('pair');
 chunk=data.chunk;
 peer.textContent='Connected to '+data.receiver;
 document.querySelector('aside').hidden=false;
 if(data.downloads){showDownloads(data.downloads);return}
 document.querySelector('h1').textContent='Send to your PC';
 choose.hidden=false;
 choose.disabled=false;
 }catch{peer.textContent='Check Wi-Fi and scan the current PC code again.'}
}
pair();
choose.onclick=()=>picker.click();
// Keep only one page of controls mounted. A queue entry holds a File handle,
// never the file contents. Only the active item has a hash or a chunk buffer.
const pageSize=8;
let page=0,finished=0,confirmed=0,selected=0;
const pager=document.getElementById('pager');
const back=document.getElementById('backPage');
const forward=document.getElementById('nextPage');
back.onclick=()=>{page--;render()};
forward.onclick=()=>{page++;render()};
picker.onchange=()=>{
 if(busy||!picker.files.length)return;
 if(files.length===finished){
  files.length=0;
  page=finished=confirmed=selected=0;
 }
 for(const f of picker.files){
  selected+=f.size;
  files.push({f,name:f.name,size:f.size,n:0});
 }
 picker.value='';
 render();
};
function rowFor(x,index){
 const row=document.createElement('article');
 row.innerHTML='<div><span></span><small></small><progress value="0"></progress></div><button>×</button>';
 row.querySelector('span').textContent=x.name;
 const label=row.querySelector('small'),bar=row.querySelector('progress');
 label.textContent=x.done?'Verified · '+size(x.size)+(x.saved===x.name?'':' · Saved as '+x.saved):x.error||size(x.size);
 label.className=x.done?'done':'';
 bar.setAttribute('aria-label',x.name);
 bar.value=x.done?1:x.n/(x.size||1);
 bar.hidden=!busy&&!x.done&&!x.n;
 const remove=row.lastChild;
 remove.hidden=busy||x.done;
 remove.setAttribute('aria-label','Remove '+x.name);
 remove.onclick=()=>{
  if(busy)return;
  selected-=x.size;
  files.splice(index,1);
  render();
 };
 queue.append(row);
 return {label,bar};
}
function render(){
 queue.replaceChildren();
 page=Math.min(page,Math.floor(Math.max(0,files.length-1)/pageSize));
 const complete=files.length>0&&files.length===finished;
 const start=page*pageSize,end=Math.min(start+pageSize,files.length);
 pager.hidden=busy||files.length<=pageSize;
 back.disabled=page===0;
 forward.disabled=end===files.length;
 document.getElementById('range').textContent=(start+1)+'–'+end+' / '+files.length;
 if(!busy)for(let i=start;i<end;i++)rowFor(files[i],i);
 summary.hidden=!files.length;
 choose.textContent=complete?'Send more files':files.length?'＋ Add files':'＋ Select files';
 choose.hidden=busy;
 send.hidden=complete||busy;
 send.disabled=busy||complete;
 send.textContent='Send files';
 total.hidden=files.length<2;
 total.value=complete?1:confirmed/(selected||1);
 info.textContent=complete?'All files verified on your PC.':files.length+' selected · '+size(selected);
 info.className=complete?'done':'';
}
function progress(x){
 const bytes=confirmed+x.n;
 total.value=selected?bytes/selected:finished/files.length;
 info.textContent='File '+(finished+1)+' of '+files.length+' · '+size(bytes)+' of '+size(selected)+' confirmed';
}
async function slice(f,n){return new Uint8Array(await f.slice(n,n+chunk).arrayBuffer())}
async function upload(x){
 const {f}=x;
 queue.replaceChildren();
 const {label,bar}=rowFor(x,finished);
 progress(x);
 if(!Number.isSafeInteger(f.size))throw Object.assign(new Error("This browser cannot report the exact file size."),{status:400});
 if(!x.hash){
 const h=sha256.create();
 for(let i=0;i<f.size;i+=chunk){
 label.textContent='Preparing · '+size(i)+' / '+size(f.size);
 h.update(await slice(f,i));
 }
 x.hash=h.hex();
 }
 for(let tries=0;;){
 try{
 let s=await api('start',JSON.stringify({name:f.name,size:f.size,hash:x.hash}),{'Content-Type':'application/json'});
 let then=performance.now(),rate=0,samples=0;
 x.n=s.offset;bar.value=x.n/(f.size||1);progress(x);
 while(x.n<f.size){
 const bytes=await slice(f,x.n);
 s=await api('put?id='+s.id+'&at='+x.n,bytes,{'Content-Type':'application/octet-stream',Digest256:sha256(bytes)});
 const now=performance.now(),speed=(s.offset-x.n)*1000/Math.max(1,now-then);
 rate=rate ? .7*rate+.3*speed : speed;then=now;
 x.n=s.offset;bar.value=x.n/f.size;tries=0;
 label.textContent=size(x.n)+' · '+size(rate)+'/s'+(++samples>1?' · '+Math.ceil((f.size-x.n)/rate)+'s left':'');
 progress(x);
 }
 label.textContent='Verifying on PC…';
 s=await api('finish?id='+s.id);
 if(s.state!=='Completed'||s.offset!==f.size)throw new Error('Incomplete confirmation');
 x.saved=s.saved;
 x.done=true;
 x.f=null;
 x.hash=null;
 return;
 }catch(e){
 if((e.status&&![408,429,503].includes(e.status))||tries>=4)throw e;
 label.textContent='Interrupted · reconnecting…';
 await new Promise(resolve=>setTimeout(resolve,1000*2**tries++));
 }
 }
}
send.onclick=async()=>{
 if(busy)return;
 busy=true;
 render();
 try{
  while(finished<files.length){
   const x=files[finished];
   x.error='';
   await upload(x);
   confirmed+=x.size;
   finished++;
  }
  busy=false;
  page=0;
  render();
 }catch(e){
  busy=false;
  page=Math.floor(finished/pageSize);
  files[finished].error=e.status===422?'Verification failed':'Interrupted';
  render();
  info.textContent=e.status?e.message:'Check Wi-Fi and try again.';
  send.textContent='Retry';
 }
};

function showDownloads(items){
 document.querySelector('h1').textContent='Save to your phone';
 const note=document.querySelector('aside');
 note.querySelector('strong').textContent='Keep sharing open on your PC.';
 note.querySelector('p').textContent='Tap Download for each file. Check progress in your browser’s Downloads. On iPhone, look in Files → Downloads.';
 function draw(){
  queue.replaceChildren();
  const start=page*pageSize;
  for(const item of items.slice(start,start+pageSize)){
   const row=document.createElement('article');
   const details=document.createElement('div');
   const bytes=document.createElement('small');
   const link=document.createElement('a');
   details.textContent=item.name;
   bytes.textContent=size(item.size);
   details.append(bytes);
   link.href=item.url;
   link.download=item.name;
   link.textContent='Download';
   link.setAttribute('aria-label','Download '+item.name);
   row.append(details,link);
   queue.append(row);
  }
  pager.hidden=items.length<=pageSize;
  back.disabled=page===0;
  forward.disabled=start+pageSize>=items.length;
  document.getElementById('range').textContent=(start+1)+'–'+Math.min(start+pageSize,items.length)+' of '+items.length;
 }
 back.onclick=()=>{page--;draw()};
 forward.onclick=()=>{page++;draw()};
 draw();
}
