"""仅作外部观测。主机整卡和合成器的读数不归到游戏进程。"""
import bench as b
import time,subprocess
b.gate()
end=time.monotonic()+float(__import__('sys').argv[1])
with (b.ev/'host.csv').open('a',encoding='utf8') as f:
    while time.monotonic()<end:
        if (b.raw/'halt-observer').exists():break
        text=b.shell("date +%H:%M:%S.%3N; dumpsys xrtruntime info_only |grep 'Compositor fps'|tail -1")
        gpu=subprocess.check_output(['nvidia-smi','--query-gpu=utilization.gpu,memory.used','--format=csv,noheader,nounits']).decode().strip()
        f.write(text.replace('Compositor fps:','').replace('\r','').replace('\n',',')+','+gpu+'\n');f.flush()
        time.sleep(3)
