# -*- coding: utf-8 -*-
import os
import sys
import IBEGui
import subprocess

args = sys.argv
#args[1]-工作路径，args[2]-分析类型，args[3]-simdroid路径，args[4]-ibeName
IBEGui.showMainWindow()
if args[2] == "0" or args[2] == "1":
    IBEGui.activateWorkbench('StructureWorkbench')
    IBE.ConfigSet('AnalysisDimension', '3d')
    IBE.ConfigSet('AnalysisDomain', 'st')
else:
    IBEGui.activateWorkbench('StructureWorkbench')
    IBEGui.activateWorkbench('ThermalWorkbench')
    IBE.ConfigSet('AnalysisDimension', '3d')
    IBE.ConfigSet('AnalysisDomain', 'st&th')
if IBE.ActiveDocument is not None:
    IBE.closeDocument(IBE.ActiveDocument.Name)

ibePath = args[1]+"\\"+args[4]
launch_ibe_command = args[3] + "\\IBE.exe " + ibePath + " -l"

startupinfo = subprocess.STARTUPINFO()
startupinfo.dwFlags |= subprocess.STARTF_USESHOWWINDOW
startupinfo.wShowWindow = 0  # SW_HIDE

process = subprocess.Popen(
    launch_ibe_command,
    startupinfo=startupinfo,
    creationflags=subprocess.CREATE_NO_WINDOW  # 标记进程组，方便追踪
)
print("APP_PID:", process.pid)