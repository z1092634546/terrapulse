"""Run with playwright and Chromium from the repo to refresh the embedded PNG atlases."""
import base64, pathlib, shutil
from playwright.sync_api import sync_playwright
root=pathlib.Path(__file__).resolve().parents[1]
with sync_playwright() as pw:
    page=pw.chromium.launch(executable_path=shutil.which("chromium")).new_page()
    page.set_content((root.parent/"rally/index.html").read_text())
    for sheet in ("Body","Head","Tail"):
        data=page.evaluate("""sheet=>{
          let a=document.createElement('canvas')
          a.width=(sheet==='Body'?12:16)*128
          a.height=(sheet==='Body'?16:sheet==='Head'?2:1)*128
          const saved=[head,tail,c,short]
          c=a.getContext('2d');c.lineJoin=c.lineCap='round'
          head=tail=()=>{}
          for(let y=0;y<a.height/128;y++)for(let x=0;x<a.width/128;x++){
            c.save();c.translate(128*x+64,128*y+113);c.scale(.68,.68)
            if(sheet==='Body'){
              short=y>=8;figure(0,x,false,0,y%4===3?1:0,[0,-1,1,0][y%4])
            }else if(sheet==='Tail')saved[1](x,roster[x][2])
            else local(0,-93,()=>saved[0](x,!!y),-.08)
            c.restore()
          }
          ;[head,tail,c,short]=saved
          return a.toDataURL().split(',')[1]
        }""",sheet)
        (root/'Assets/Resources'/(sheet+'.bytes')).write_bytes(base64.b64decode(data))
