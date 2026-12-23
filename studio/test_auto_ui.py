"""Offline browser test against the unpacked community UI (pass home.html)."""
from pathlib import Path
import sys
from playwright.sync_api import sync_playwright

with sync_playwright() as pw:
    b = pw.chromium.launch(channel='msedge',headless=True)
    page = b.new_page(viewport={'width':1280,'height':850})
    page.set_default_timeout(3500)
    errors=[]
    page.on('pageerror',lambda e:errors.append(str(e)))
    page.add_init_script('window.sent=[];window.chrome.webview={postMessage:x=>sent.push(x),addEventListener:(e,f)=>window.dispatch=(kind,value)=>f({data:{id:"projects",kind,value}})}')
    page.goto(Path(sys.argv[1]).resolve().as_uri())
    page.evaluate('openProjects()')
    page.get_by_role('button',name='Auto_WeLearn').click()
    def last():
        return page.evaluate('sent.filter(x=>x[1]==="autowe").at(-1)[2]')
    def state(**args):
        page.evaluate('d=>dispatch("autowe",d)',dict(text='ok',**args))
    v=dict(tag='v1.0b',sha='a'*64,size=32061859)
    assert last()=='local'
    state(local=v,busy=False)
    assert '下载并启动' not in page.locator('#awstate').inner_text()
    page.get_by_text('一键启动',exact=True).click()
    assert last()=='run'
    assert page.evaluate('sent.filter(x=>x[1]==="autowe").map(x=>x[2])')==['local','run']
    state(local=v,busy=False)
    page.get_by_text('检查更新',exact=True).click()
    assert last()=='check'
    state(local=None,busy=False)
    page.get_by_text('在线修复并启动',exact=True).click()
    assert last()=='update'
    state(remote=v,busy=True,received=0)
    page.evaluate('dispatch("autobytes",{received:125,total:250})')
    assert '50%' in page.locator('#awstate').inner_text()
    page.get_by_text('取消',exact=True).click()
    assert last()=='cancel'
    state(local=v,remote=dict(v,tag='v1.1',sha='b'*64),busy=False)
    page.get_by_text('更新并启动',exact=True).click()
    assert last()=='update'
    state(local=v,remote=v,running=True,busy=False)
    assert '独立窗口' in page.locator('#awstate').inner_text()
    state(local=v,remote=v,busy=False)
    page.get_by_text('一键启动',exact=True).click()
    assert last()=='run'
    page.evaluate("go('market')")
    assert page.locator('.plug').count()==8
    assert not errors,errors
    b.close()
    print('PASS market, bundled launch without update, repair, progress, cancellation and update')

