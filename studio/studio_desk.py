"""Studio form adapter. No credentials in arguments or command history."""
import os, sys, time, json, threading, logging, runpy
mode, target = sys.argv[1:]
sys.argv = [target]
sys.path.insert(0, os.path.dirname(target))
output = sys.stdout
lock = threading.RLock()
def emit(text, **data):
    with lock:
        print('@desk ' + json.dumps(dict(text=text, **data), ensure_ascii=False), file=output, flush=True)
def receive():
    return json.loads(sys.stdin.buffer.readline().decode('utf-8'))
cfg = receive()
if mode != 'torch':
    sys.stdout = sys.stderr = open(os.devnull, 'w')
    logging.disable(logging.CRITICAL)
def study():
    import main as m
    common, bank, _ = m.init_config()
    common.update(username=cfg['user'],password=cfg.pop('password'),_explicit_user=True,
        use_cookies=False,skip_work=True,no_cache=True,jobs=int(cfg['jobs']),speed=float(cfg['speed']),notopen_action='continue')
    client=m.init_chaoxing(common,bank)
    emit('正在登录学习通')
    if not client.login(login_with_cookies=False)['status']:
        return emit('登录失败，请核对账号或在官网完成验证', error=True)
    courses=list(client.get_course_list())
    if not courses:
        return emit('账号已登录，未取得课程',error=True)
    emit('已登录，请选择课程',courses=[str(c['title']) for c in courses])
    course=courses[int(receive()['index'])]
    emit('正在读取章节')
    original=client.get_course_point
    chapter=m.process_chapter
    seen={}
    total=0
    def points(*a,**kw):
        nonlocal total
        result=original(*a,**kw)
        total=len(result['points'])
        emit('章节已载入',done=0,total=total)
        return result
    def track(cx,c,point,speed):
        emit('正在检查 '+str(point.get('title','章节')))
        result=chapter(cx,c,point,speed)
        with lock:
            seen[id(point)]=result.name
            emit(str(point.get('title','章节'))+' · '+{'SUCCESS':'已处理','ERROR':'失败','NOT_OPEN':'未开放'}.get(result.name,result.name),done=len(seen),total=total)
        return result
    client.get_course_point=points
    m.process_chapter=track
    m.process_course(client,course,common)
    emit('本轮结束 · 已检查 %d 章，未成功 %d 章。请在官网核对记录'%(len(seen),sum(x!='SUCCESS' for x in seen.values())))
def seat():
    from utils import reserve
    s=reserve(sleep_time=1,max_attempt=1,enable_slider=False,reserve_next_day=cfg['day']=='1')
    request=s.requests.request
    def secure(method,url,**kw):
        if not url.startswith('https://'):
            raise ValueError()
        kw.update(verify=True,timeout=20)
        return request(method,url,**kw)
    s.requests.request=secure
    emit('正在登录座位系统')
    s.get_login_status()
    if not s.login(cfg['user'],cfg.pop('password'))[0]:
        return emit('登录失败，请核对账号或在官网完成验证',error=True)
    s.requests.headers.update({'Host':'office.chaoxing.com'})
    emit('已登录 · 请核对预约信息',confirm=True)
    if receive().get('confirm') is not True: return
    emit('正在提交一次预约')
    ok=s.submit([cfg['start'],cfg['end']],cfg['room'],[cfg['seat']],False)
    emit('预约成功，请到平台查看凭证' if ok else '预约未成功，请在官网检查余位、开放时间或完成验证',error=not ok)
def tech():
    import pandalearning as p
    if not p.gl.is_init: p.gl.init_global()
    p.gl.nohead=True
    p.gl.lock=False
    p.gl.pushmode='0'
    p.gl.pushprint=lambda *a,**k:None
    emit('正在连接学习强国登录页')
    from selenium import webdriver
    opts=webdriver.ChromeOptions()
    opts.add_argument('--headless')
    b=webdriver.Chrome(executable_path=os.path.abspath('chrome/chromedriver.exe'),options=opts)
    try:
        b.set_window_size(1050,810)
        b.get('https://pc.xuexi.cn/points/login.html')
        for i in range(int(cfg['timeout'])//3):
            if b.title=='我的学习':break
            if '维护' in b.title:raise RuntimeError()
            if '扫码' in b.find_element_by_tag_name('body').text:
                emit('请用学习强国 App 扫码确认',qr=b.get_screenshot_as_base64())
            elif i>=6:
                return emit('官网未显示扫码入口，请检查网络或更新浏览器后重试',error=True)
            time.sleep(3)
        else:return emit('扫码超时，请重新启动',error=True)
        cookies=b.get_cookies()
    finally:b.quit()
    emit('已扫码，正在读取积分',qr='')
    total,scores=p.show_score(cookies)
    emit('当前总积分 '+str(total),confirm=True)
    if receive().get('confirm') is not True:return
    uid=p.user.get_userId(cookies)
    if cfg['task']=='article':
        emit('正在运行文章模块')
        p.article(uid,cookies,p.user.get_article_index(uid),scores)
    elif cfg['task']=='video':
        emit('正在运行视频模块')
        p.video(uid,cookies,1,scores)
    total,_=p.show_score(cookies)
    emit('本轮结束 · 当前总积分 '+str(total))
def torch_demo():
    os.environ['OMP_NUM_THREADS']=os.environ['MKL_NUM_THREADS']=cfg['threads']
    import torch
    torch.manual_seed(int(cfg['seed']))
    count=int(cfg['repeat'])
    for i in range(count):
        emit('运行示例 '+os.path.basename(target),done=i,total=count)
        runpy.run_path(target,run_name='__main__')
        emit('已执行 %d 次'%(i+1),done=i+1,total=count)
try:
    emit('正在载入项目模块')
    {'study':study,'seat':seat,'tech':tech,'torch':torch_demo}[mode]()
except (Exception,SystemExit) as exc:
    if mode=='torch':
        import traceback
        traceback.print_exc(file=output)
    emit('运行中断 · '+type(exc).__name__+'，请检查网络、登录验证和项目依赖',error=True)
    sys.exit(1)

