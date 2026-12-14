package com.pasukalu.tokyoplatformxr.runtime
import android.os.Debug
import android.os.SystemClock
import android.util.Log

// 仅供隔离的调试包。逐帧保留原始样本，批量写日志，计时区不做格式化、PSS 或 I/O。
object Meter {
    var mode="idle"
    var side=0
    var rays=0
    var nativeNs=0L
    var count=0
    private var prev=0L
    private var start=0L
    private var cpu=0L
    private var serial=""
    private var line=StringBuilder()
    fun begin(name:String) {
        flush()
        serial=name
        prev=0;side=0;rays=0;count=0
        Log.i("R6TEST","BEGIN $name")
    }
    fun before() {
        nativeNs=0; start=SystemClock.elapsedRealtimeNanos();cpu=Debug.threadCpuTimeNanos()
    }
    fun after() {
        val c=Debug.threadCpuTimeNanos()-cpu
        val wall=SystemClock.elapsedRealtimeNanos()-start
        if(serial.isEmpty())return
        if(prev!=0L){
            line.append(start-prev).append(',').append(wall).append(',').append(c).append(',').append(nativeNs).append(';')
            count++
            if(count%32==0) flush()
        }
        prev=start
    }
    fun flush(){
        if(line.isNotEmpty())Log.i("R6TEST","S $serial $line")
        line.setLength(0)
    }
    fun stop(){
        flush(); Log.i("R6TEST","END $serial n=$count commits=$side casts=$rays")
        serial="";prev=0
    }
}
