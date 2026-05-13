# -*- coding: utf-8 -*-
import os,shutil
import sys
import re
import winreg
import IBEGui


def main(args):
    # args[0]-脚本路径，args[1]-工作路径，args[2]-几何路径，args[3]-分析类型，args[4]-simdroid路径
    ibeName = os.path.basename(args[2]).split(".")[0]
    tempIbe = args[1]+"\\"+ibeName+".ibe"
    if os.path.isfile(tempIbe):
        os.remove(tempIbe)

    IBEGui.showMainWindow()
    if args[3]=="0" or args[3]=="1":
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
    IBE.newDocument(tempIbe)
    IBE.ActiveDocument.saveAs(tempIbe)
    IBE.closeDocument(IBE.ActiveDocument.Name)
    # os.remove(_work_path + '\\Untitled.ibe')
    # shutil.rmtree(_work_path + '\\Untitled')
    #IBE.openDocument(tempIbe)
    IBEGui.showMainWindow()
    import ImportGui
    ImportGui.insert(args[2], ibeName)
    IBEGui.SendMsgToActiveView("ViewFit")
    IBE.ActiveDocument.recompute()
    IBE.ActiveDocument.saveAs(tempIbe)
    IBE.closeDocument(IBE.ActiveDocument.Name)
    launch_ibe_command = args[4]+"\\IBE.exe "+tempIbe+" -l"
    os.system(launch_ibe_command)

if __name__ == "__main__":
    main(sys.argv)