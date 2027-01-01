import tempfile,subprocess,time,os,hashlib
from pathlib import Path
from playwright.sync_api import sync_playwright
def start():
 global proc,url,key
 proc=subprocess.Popen(['dotnet','Tests/bin/Debug/net10.0/TransferRelay.Tests.dll',str(dst)],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
 url,key=proc.stdout.readline().strip().split('#')
def stop():
 proc.communicate('\n',timeout=60)
def sha(p):
 with open(p,'rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
with tempfile.TemporaryDirectory() as tmp,sync_playwright() as pw:
 dst=Path(tmp)/'out';dst.mkdir()
 source=Path(tmp)/'Sample.bin';source.write_bytes(os.urandom(20*1048576+7))
 client=pw.request.new_context()
 b=pw.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH', '/usr/bin/chromium'),args=['--no-proxy-server'])
 p=b.new_page(viewport={'width':375,'height':812},has_touch=True)
 p.set_default_timeout(60000)
 p.on('pageerror',lambda e:print(e,flush=True))
 def select():
  p.goto('about:blank')
  p.goto(url+'#'+key)
  p.wait_for_selector('#choose:enabled',timeout=30000)
  p.set_input_files('#picker',str(source))
  p.tap('#send')
 try:
  start()
  def post(**h):return client.post(url+'pair',headers=h,timeout=60000).status
  for headers,code in [({},401),({'Authorization':'Bearer wrong'},401),({'Origin':'https://example.org'},403),({'Host':'wrong'},403),({'Authorization':'Bearer '+key},200)]:assert post(**headers)==code
  p.route('**/put?*',lambda r:r.abort() if 'at=8388608' in r.request.url else r.continue_())
  select();p.get_by_text('Interrupted',exact=False).first.wait_for(timeout=120000)
  old=key;stop();start();assert post(Authorization='Bearer '+old)==401
  offsets=[]
  p.unroute('**/put?*')
  p.on('request',lambda r:offsets.append(int(r.url.split('at=')[1])) if '/put?' in r.url else None)
  t=time.monotonic();select()
  p.get_by_text('All files verified',exact=False).wait_for(timeout=240000)
  print('Resume',offsets[0],'elapsed',time.monotonic()-t,flush=True)
  assert offsets[0]==8388608 and sha(source)==sha(dst/source.name)
  assert not p.locator("#total").is_visible()
  p.screenshot(path=str(dst/'sender.png'),full_page=True)
  p.set_viewport_size({'width':320,'height':600})
  assert p.evaluate('document.documentElement.scrollWidth<=innerWidth')
  # Measure an in-browser synthetic selection separately from a real HTTP batch.
  ms=p.evaluate("""()=>{
    const data=new DataTransfer();
    for(let i=0;i<10000;i++)data.items.add(new File([],i+'.txt'));
    const start=performance.now();
    picker.files=data.files;picker.dispatchEvent(new Event('change'));
    document.body.getBoundingClientRect();
    return performance.now()-start;
  }""")
  assert p.locator("article").count()==8 and "10000 selected" in p.inner_text("#info")
  print("10000 file selection and layout ms",ms,flush=True)
  p.tap("#nextPage")
  assert p.locator("article span").first.inner_text()=="8.txt"
  p.locator("article button").first.tap()
  assert "9999 selected" in p.inner_text("#info")
  p.goto("about:blank");p.goto(url+"#"+key)
  p.wait_for_selector("#choose:enabled")
  ops=[]
  def track(r):
   path=r.url.split("?")[0].split("/")[-1]
   if path in ("start","put","finish"):ops.append(path)
  p.on("request",track)
  batch=[{"name":"doc-"+str(i)+".bin","mimeType":"application/octet-stream","buffer":os.urandom(97+i)} for i in range(125)]
  p.set_input_files("#picker",batch)
  assert "125 selected" in p.inner_text("#info")
  t=time.monotonic();p.tap("#send")
  p.get_by_text("All files verified",exact=False).wait_for(timeout=600000)
  assert ops==["start","put","finish"]*len(batch)
  assert all((dst/item["name"]).read_bytes()==item["buffer"] for item in batch)
  print("125 files verified sequentially in",time.monotonic()-t,flush=True)
  p.screenshot(path=str(dst/'batch.png'),full_page=True)
  p.set_input_files("#picker",[{"name":str(i)+".txt","mimeType":"text/plain","buffer":b"x"} for i in range(2)])
  assert p.inner_text("#send")=="Send files" and p.locator("article").count()==2
  p.tap("#send");p.get_by_text("All files verified",exact=False).wait_for()
  assert (dst/"1.txt").read_bytes()==b"x"
  p.set_input_files("#picker",[{"name":"retry.txt","mimeType":"text/plain","buffer":b"again"}])
  p.route("**/start",lambda r:r.fulfill(status=409,body="Retry test"),times=1)
  p.tap("#send");p.get_by_text("Retry",exact=True).wait_for()
  p.tap("#send");p.get_by_text("All files verified",exact=False).wait_for()
  assert (dst/"retry.txt").read_bytes()==b"again" and p.inner_text("#choose")=="Send more files"
  print("Sequential batch, retry and send more passed")
  # Re-send after organizing files while the receiver stays online.
  def resend(name, data):
   p.set_input_files("#picker", [{"name":name,"mimeType":"application/octet-stream","buffer":data}])
   p.tap("#send")
   p.get_by_text("All files verified",exact=False).wait_for()
   assert (dst/name).read_bytes()==data
  joined="র\u200d্যাব-👩‍👩‍👧.bin"
  resend(joined,b"joined")
  (dst/joined).rename(dst/"organized.bin")
  resend(joined,b"joined")
  assert (dst/"organized.bin").read_bytes()==b"joined"
  print("Unicode filename and live re-send passed")
 finally:
  b.close()
  if proc.poll()==None:stop()
