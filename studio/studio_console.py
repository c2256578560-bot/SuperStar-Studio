"""Bridge text projects to Studio's redirected input and output."""
import os, sys, getpass, runpy
mode, target, *args = sys.argv[1:]
sys.argv = [target, *args]
sys.path.insert(0, os.path.dirname(target))
def secret(prompt='密码：', stream=None):
    return input(prompt)
if mode == 'study':
    sys.stdin.isatty = lambda: True
    getpass.getpass = secret
if mode == 'sign':
    print('启动后会尝试签到。请先核对原项目说明和授权范围。')
    name=input('输入学习通账号，或直接回车退出：').strip()
    if not name: sys.exit(0)
    password=secret('输入密码（不回显）：')
    if not password: sys.exit(0)
    if input('输入 RUN 确认运行原项目，其他输入退出：')!='RUN': sys.exit(0)
    os.environ.update(USERNAME=name,PASSWORD=password,SENDKEY='',TGCHATID='',BOTTOKEN='',ADDRESS='')
if mode=='seat' and not args:
    import json
    with open(os.path.join(os.path.dirname(target),'config.json'),encoding='utf-8-sig') as f:
        users=json.load(f).get("reserve",[])
    print('已加载配置，人数：',len(users))
    print('请先在项目卡片点「配置」确认所有账号、日期与座位。')
    if not users or input('输入 RUN 启动原项目的预约计划，直接回车退出：')!='RUN':
        sys.argv.append('--help')
runpy.run_path(target,run_name='__main__')
