# -*- coding: utf-8 -*-
import os,sys
import traceback

import IBEGui
IBEGui.showMainWindow()  # 如果用bat运行，则保留此行，如果打开软件在控制台运行，则注释此行
import IBEApi
import MeshApi
import StructureApi
import PostApi
import json

# 当加载对象为一个时，在知识库中寻找，若元素名称被加载对象名称包含，则返回知识库元素；当加载对象为多个时，若元素名称等于加载的标签，则返回知识库元素
def findInfo(element,elementKey,library):
    loadInfo = None
    if len(element["location"])==1:
        for key in library:
            if (key in element["location"][0][0] or key.split("#")[0] in element["location"][0][0] ) and library[key]["type"] in elementKey:
                loadInfo = library[key]
    else:
        for key in library:
            if key==element["label"]:
                loadInfo = library[key]
    return loadInfo

def getAmp(element):
    Amplitude = None
    if element!= "":
        am = IBEApi.GetObjectByLabel(element)
        if len(am) == 1:
            Amplitude = am[0]
    return Amplitude

args = sys.argv
# 知识库文件
# konwJson = r"D:\0post\12-chongda\wpf\program\MachineAutoSim\MachineAutoSim\script\Script\knowledgeLibrary.json"
konwJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\knowledgeLibrary.json"
knowledge = json.load(open(konwJson, 'r', encoding='utf-8-sig'))
# 额外的参数文件
paraJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\parameters.json"
parameters = json.load(open(paraJson, 'r', encoding='utf-8'))
#----------------------------建立/修改模型---------------------------
# 读取json文件
# workpath = os.path.dirname(os.path.abspath(__file__))  # 如果是用bat运行，则路径用这个
# args[1]-workpath，args[2]-原始ibe路径，args[3]-几何路径，args[4]-原始json路径，args[5]-修改的json文件路径
workpath = args[1]   # 如果是通过控制台运行，则路径用这个
file = open(args[4], 'r', encoding='utf-8')
data = json.load(file)

file1 = open(args[5], 'r', encoding='utf-8')
dataChange = json.load(file1)

# 打开模型
IBEGui.activateWorkbench('StructureWorkbench')
IBE.ConfigSet('AnalysisDimension', '3d')
IBE.ConfigSet('AnalysisDomain', 'st')
IBEApi.Open(args[2])

originName = os.path.basename(args[2]).split(".ibe")[0]
path1 = workpath+"\\"+originName+"-modify"
# 错误日志文件
if not os.path.exists(path1):
    os.makedirs(path1)

logFile = open(path1+"\\logError.txt", "w", encoding="utf-8")

partNames = []
for ele in dataChange["ChangePart"]:
    if ele.endswith(".par"):
        partNames.append(ele.split(":")[1].split(".")[0])

# 循环所有修改几何，获取其几何的标签及关联的对象，包括网格控制、网格划分、部件、约束、绑定、接触、载荷等
nameList = []
labelList = []
for partName in partNames:
    part = IBEApi.GetObjectByLabel(partName)[0]
    inList = part.InList
    nameList.append(part.Name)
    labelList.append(part.Label)
    for ele in inList:
        if ele.Name not in nameList:
            nameList.insert(0,ele.Name)
            labelList.insert(0,ele.Label)

for name in nameList:
    App.activeDocument().removeObject(name)

try:
    IBEApi.ImportFile(args[3], IBEApi.ImportType.STEP)
except Exception as e:
    logFile.write("导入几何出错:\n" + traceback.format_exc() + "\n")

meshData = data["Mesh"]
for key in partNames:
    part = IBEApi.GetObjectByLabel(key)[0]
    try:
        # 划分网格
        if meshData[key]["location"] != [""]:
            References = [(part, meshData[key]["location"])]
            MeshApi.SurfaceMeshControl.create(References, "faceControl", meshData[key]["localSize"])
        if parameters["elementOrder"] == 1:
            MeshApi.MeshSingleShape(part, key + "_mesh", meshData[key]["globalSize"],parameters["minsize"] * meshData[key]["globalSize"],MeshApi.MeshFinenessType.Moderate,MeshApi.MeshElementType.LinearTetrahedron, False, False, 0.001)
        elif parameters["elementOrder"] == 2:
            MeshApi.MeshSingleShape(part, key + "_mesh", meshData[key]["globalSize"], parameters["minsize"] * meshData[key]["globalSize"],MeshApi.MeshFinenessType.Moderate,MeshApi.MeshElementType.QuadraticTetrahedron, False, False, 0.001)
        # 定义部件
        StructureApi.Component3D.create(key + "_Part", StructureApi.ReferenceType.Part,[(IBEApi.GetObjectByLabel(key)[0], ("Solid1")), ], 0, False, False, False, False, False, False, 0, 1, 0, False, False,IBEApi.GetObjectByLabel(data["Material"][key])[0], None, 0, 1, None)
    except Exception as e:
        logFile.write("网格划分或创建部件[" + key + "]:\n" + traceback.format_exc() + "\n")

# 定义约束
for key in data["Constraint"]:
    try:
        if data["Constraint"][key]["label"] in labelList and "CommonConstrain" in key:
            geo_list = []
            for temp in data["Constraint"][key]["location"]:
                geo_list.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
            tx = ty = tz = rx = ry = rz = False
            for i in data["Constraint"][key]["freedom"]:
                if i == "1":
                    tx = True
                elif i == "2":
                    ty = True
                elif i == "3":
                    tz = True
                elif i == "4":
                    rx = True
                elif i == "5":
                    ry = True
                elif i == "6":
                    rz = True
            StructureApi.CommonConstraint.create(data["Constraint"][key]["label"], StructureApi.ReferenceType.Part,
                                                 geo_list, DOFType=StructureApi.DOFType.default, Tx=tx, Ty=ty, Tz=tz,
                                                 Rx=rx, Ry=ry, Rz=rz)
    except Exception as e:
        logFile.write("创建约束条件出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 定义接触
contactData = data["Contact"]
for key in data["Contact"]:
    try:
        if contactData[key]["label"] in labelList:
            master_face = [IBEApi.GetObjectByLabel(contactData[key]["main"][0])[0], (contactData[key]["main"][1])]
            slaver_face = [IBEApi.GetObjectByLabel(contactData[key]["slaver"][0])[0], (contactData[key]["slaver"][1])]
            if "Tie" in key:
                StructureApi.Tie.create(contactData[key]["label"], 1, StructureApi.ReferenceType.Part, master_face,
                                        StructureApi.ReferenceType.Part, slaver_face, 0,
                                        contactData[key]["normalInfluence"], 1, 1, 0, 0, 0, 1, False)
            elif "SurfaceToSurfaceContact" in key or "AutomaticContact" in key:
                StructureApi.ContactFF.create(contactData[key]["label"], StructureApi.ReferenceType.Part, master_face,
                                              StructureApi.ReferenceType.Part, slaver_face, 1, 2, 0, 0.0, 0,
                                              contactData[key]["friction"], 1.0, 1000, 1, 0.05, 0, 0, 0, 0.01, 0.01,
                                              0.000001, 4, 1, 1e6, 0, 0, 0, 0, 0.0, 0, 0.0, 1, 5.0, 0.1)
    except Exception as e:
        logFile.write("创建接触关系出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 定义载荷
loadData = data["Load"]
loadLibrary = knowledge["Load_Static"]
for key in loadData:
    try:
        if loadData[key]["label"].endswith("(Created)"):
            label = loadData[key]["label"]
        else:
            label = loadData[key]["label"]+"(Created)"
        if label in labelList:
            list_location = []
            for temp in loadData[key]["location"]:
                list_location.append([IBEApi.GetObjectByLabel(temp[0])[0],temp[1]])
            loadInfo = findInfo(loadData[key],key, loadLibrary)
            if loadInfo is not None:
                Amplitude = getAmp(loadInfo["amplitude"])
                if loadInfo["type"] == "Pressure":
                    StructureApi.Pressure.create(loadData[key]["label"], IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],StructureApi.ReferenceType.Part, list_location,StructureApi.DistributeType.Uinform, None, float(loadInfo["value"])/1000, 1,Amplitude)
                elif loadInfo["type"] == "SurfaceTraction":
                    ValueX = 0
                    ValueY = 0
                    ValueZ = 0
                    if loadInfo["loadType"] == "合力[N]":
                        loadtype = StructureApi.LoadType.Resultant_Force
                        ValueX = loadInfo["x"] * 1000
                        ValueY = loadInfo["y"] * 1000
                        ValueZ = loadInfo["z"] * 1000
                    else:
                        loadtype = StructureApi.LoadType.Distributed_Force
                        ValueX = loadInfo["x"] / 1000
                        ValueY = loadInfo["y"] / 1000
                        ValueZ = loadInfo["z"] / 1000
                    obj=StructureApi.SurfaceTraction.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0], loadtype,StructureApi.ReferenceType.Part, list_location, None,StructureApi.DistributeType.Uinform, None, ValueX=ValueX, ValueY=ValueY,ValueZ=ValueZ, ValueXI=0.0, ValueYI=0.0, ValueZI=0.0,AmplitudeFunction=None)
                    obj.Object.AmplitudeFunction = Amplitude
    except Exception as e:
        logFile.write("创建载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")

IBEFile = workpath+"\\"+originName+"-modify.ibe"
if os.path.exists(IBEFile):
    try:
        os.remove(IBEFile)
    except Exception as e:
        print(f"error: {e}")

IBEApi.SaveAs(IBEFile)

getResult = True
try:
    # 计算
    StructureApi.Compute()
except Exception as e:
    logFile.write("计算出错:\n" + traceback.format_exc() + "\n")

logFile.flush()  # 强制把内存数据刷入文件
current_pos = logFile.tell()
if current_pos>0:
    getResult = False

logFile.close()

# 如果计算未报错，则提取结果
if getResult:
    # 删除旧结果
    nephogramList = ["模态振型","整体应力云图","整体位移云图","StructureResult"]
    for ele in nephogramList:
        name = IBEApi.GetObjectByLabel(ele)[0].Name
        App.activeDocument().removeObject(name)

    # 加载新结果
    PostApi.AddResultModel()

    ResultModelLabel = PostApi.getResultModelLabels()[0]
    ResultModel = IBEApi.GetObjectByLabel(ResultModelLabel)[0]
    DataSources = ResultModel.getBlockNames()
    DataSourcesLabel = ResultModel.getBlockLabels()

    list1=[]
    for data in DataSources:
        if "Part:" in data:
            list1.append(data)

    # 创建振型云图
    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.Surface, PostApi.FillStyle.Interpolated,ResultModelLabel, list1, '模态振型', False, 1.0)

    # 创建整体应力应变云图
    PostApi.Nephogram.create('Mises', -1, PostApi.SurfaceStyle.Surface, PostApi.FillStyle.Interpolated,ResultModelLabel, list1, '整体应力云图', False, 1.0)
    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.Surface, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '整体位移云图', False, 1.0)

    # 隐式动力学分析步，如果是1则是模态分析步
    CaseName = ResultModel.CaseNames[0]
    TimeStep = ResultModel.getTimeSteps(CaseName)[-1]

    #写出结果值信息
    # f = open(r"D:\0post\12-chongda\wpf\workpath\implicitCase\modify\result.json", 'w', encoding='utf-8')
    f = open(workpath+"\\"+originName+"-modify\\result.json", 'w', encoding='utf-8')
    # 获取整机最大值及其位置
    # 应力
    f.write("{\n")                  # 开头大括号换行
    f.write('    "整机应力": {\n')        # 一级节点单独一行 + 缩进（2个空格，可按需改成\t或4个空格）
    #mises应力
    # tempData = {}
    result = PostApi.getBlockRangePos(ResultModelLabel, 'Mises', 0, list1, CaseName, TimeStep)

    f.write('        "MISES": ')
    json.dump([result["maxValue"],result["maxValuePos"]], f, ensure_ascii=False)  # 内部数据紧凑输出为一行
    f.write(",\n")

    #各坐标轴方向应力
    directions = ["x","y","z"]
    for i in range(3):
        result = PostApi.getBlockRangePos(ResultModelLabel, "S", i, list1, CaseName, TimeStep)
        f.write('        "' + directions[i] + '": ')
        json.dump([result["maxValue"], result["maxValuePos"]], f, ensure_ascii=False)
        if i<2:
            f.write(",\n")
        else:
            f.write("\n")

    f.write("    },\n")

    # 变形
    f.write('    "整机变形": {\n')
    result = PostApi.getBlockRangePos(ResultModelLabel, 'Displacement', -1, list1, CaseName, TimeStep)
    f.write('        "Displacement": ')
    json.dump([result["maxValue"],result["maxValuePos"]], f, ensure_ascii=False)  # 内部数据紧凑输出为一行
    f.write(",\n")
    for i in range(3):
        result = PostApi.getBlockRangePos(ResultModelLabel, "Displacement", i, list1, CaseName, TimeStep)
        f.write('        "' + directions[i] + '": ')
        json.dump([result["maxValue"], result["maxValuePos"]], f, ensure_ascii=False)
        if i < 2:
            f.write(",\n")
        else:
            f.write("\n")

    # 获取关键零件最大值及其位置
    list2=[] # 零件标签集合
    for temp in DataSourcesLabel:
        if "Part:" in temp:
            list2.append(temp)

    keyPart = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\keyPart.json"
    #keyPart = r"D:\0post\12-chongda\wpf\program\MachineAutoSim\MachineAutoSim\script\Script\keyPart.json"
    partJson = json.load(open(keyPart, 'r', encoding='utf-8'))

    partList=[]
    for part in partJson:
        for p in list2:
            if part.lower() in p.lower():
                partList.append([partJson[part],list1[list2.index(p)]])

    if len(partList)>0:
        f.write("    },\n")
    else:
        f.write("    }")

    number = 1
    if len(partList)>0:
        for part in partList:
            f.write('    "'+part[0]+'应力": {\n')
            result = PostApi.getBlockRangePos(ResultModelLabel, 'Mises', 0, [part[1]], CaseName, TimeStep)
            f.write('        "MISES": ')
            json.dump([result["maxValue"], result["maxValuePos"]], f, ensure_ascii=False)  # 内部数据紧凑输出为一行
            f.write(",\n")
            for i in range(3):
                result = PostApi.getBlockRangePos(ResultModelLabel, "S", i, [part[1]], CaseName, TimeStep)
                f.write('        "' + directions[i] + '": ')
                json.dump([result["maxValue"], result["maxValuePos"]], f, ensure_ascii=False)
                if i < 2:
                    f.write(",\n")
                else:
                    f.write("\n")

            f.write("    },\n")

            f.write('    "' + part[0] + '变形": {\n')
            result = PostApi.getBlockRangePos(ResultModelLabel, 'Displacement', -1, [part[1]], CaseName, TimeStep)
            f.write('        "Displacement": ')
            json.dump([result["maxValue"], result["maxValuePos"]], f, ensure_ascii=False)  # 内部数据紧凑输出为一行
            f.write(",\n")
            for i in range(3):
                result = PostApi.getBlockRangePos(ResultModelLabel, "Displacement", i, [part[1]], CaseName, TimeStep)
                f.write('        "' + directions[i] + '": ')
                json.dump([result["maxValue"], result["maxValuePos"]], f, ensure_ascii=False)
                if i < 2:
                    f.write(",\n")
                else:
                    f.write("\n")

            if number<len(partList):
                f.write("    },\n")
            else:
                f.write("    }\n")

            number+=1

    f.write("}")
    f.close()

# 保存并关闭文档
IBEApi.Save()
