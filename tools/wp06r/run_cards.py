import time,bench as b
b.setup(3);b.gate()
was=b.shell('dumpsys activity activities|grep topResumedActivity')
assert b.base+'/.platform.LaunchActivity' in was, '请在原应用位于前台时运行小样'
try:
    b.start(3,True,'bare')
    b.cmd('r_cards')
    for v,name in [(1,'on'),(0,'off'),(1,'restore')]:
        b.cmd('r_light','--ei v '+str(v));time.sleep(2)
        b.shot('cards-'+name)
    b.diagnostics('cards')
    print([s for s in b.trace().splitlines() if 'R6TEST' in s][-8:])
finally:
    b.stop()
    print(b.shell(f'am start -n {b.base}/.platform.LaunchActivity'))

