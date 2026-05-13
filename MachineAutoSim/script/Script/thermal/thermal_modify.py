# -*- coding: utf-8 -*-
import os,sys
import traceback

import IBE
import IBEGui
IBEGui.showMainWindow()  # 如果用bat运行，则保留此行，如果打开软件在控制台运行，则注释此行
import IBEApi
import DefinitionApi
import MaterialApi
import MeshApi
import ThermalApi
import StructureApi
import PostApi
import json
import CouplingApi

# 当加载对象为一个时，在知识库中寻找，若元素名称被加载对象名称包含，则返回知识库元素；当加载对象为多个时，若元素名称等于加载的标签，则返回知识库元素；当一个加载对象有多个加载条件时，在知识库中以#区分，再通过type比对，得到知识库元素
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
#----------------------------建立/修改模型---------------------------
# 读取json文件
# workpath = os.path.dirname(os.path.abspath(__file__))  # 如果是用bat运行，则路径用这个
# args[1]-workpath，args[2]-原始ibe路径，args[3]-几何路径，args[4]-原始json路径，args[5]-修改的json文件路径
konwJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\knowledgeLibrary.json"
knowledge = json.load(open(konwJson, 'r', encoding='utf-8-sig'))
# 额外的参数文件
paraJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\parameters.json"
parameters = json.load(open(paraJson, 'r', encoding='utf-8'))
workpath = args[1]  # 如果是通过控制台运行，则路径用这个
file = open(args[4], 'r', encoding='utf-8')
data = json.load(file)

file1 = open(args[5], 'r', encoding='utf-8')
dataChange = json.load(file1)

# 打开模型
IBEGui.activateWorkbench('StructureWorkbench')
IBEGui.activateWorkbench('ThermalWorkbench')
IBE.ConfigSet('AnalysisDimension', '3d')
IBE.ConfigSet('AnalysisDomain', 'st&th')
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

for partName in partNames:
    try:
        # 划分网格
        temp = data["Mesh"][partName]
        if temp["location"] != [""]:
            References = [(IBEApi.GetObjectByLabel(partName)[0], temp["location"])]
            MeshApi.SurfaceMeshControl.create(References, "faceControl", temp["localSize"])
        if parameters["elementOrder"] == 1:
            MeshApi.MeshSingleShape(IBEApi.GetObjectByLabel(partName)[0], partName + "_mesh", temp["globalSize"],
                                    parameters["minsize"] * temp["globalSize"],
                                    MeshApi.MeshFinenessType.Moderate,
                                    MeshApi.MeshElementType.LinearTetrahedron, False, False, 0.001)
        elif parameters["elementOrder"] == 2:
            MeshApi.MeshSingleShape(IBEApi.GetObjectByLabel(partName)[0], partName + "_mesh", temp["globalSize"],
                                    parameters["minsize"] * temp["globalSize"],
                                    MeshApi.MeshFinenessType.Moderate,
                                    MeshApi.MeshElementType.QuadraticTetrahedron, False, False, 0.001)
        # 定义结构部件
        Component = IBE.ActiveDocument.addObject("Structure::Component", "Component")
        Component.Label = partName + "_STPart"
        IBEApi.AddToGroup("Structure::ComponentGroup", "ComponentGroup", "ComponentGroup", Component)
        Component.References = [(IBEApi.GetObjectByLabel(partName)[0], ("Solid1")), ]
        Component.SolidType = 0
        if Component.SolidType == 0:
            Component.Hybrid = False
        elif Component.SolidType == 1:
            Component.Elastic = False
        Component.ThermalSolidTS = False
        Component.PiezoelectricSolid = False
        Component.FaceType = 0
        Component.ShellType = 1
        Component.Material = IBEApi.GetObjectByLabel(data["Material"][partName])[0]
        Component.Coordinate = None
        Component.RotationAngle = 1
        Component.RotationAxis = 0
        Component.LineType = 0
        if Component.LineType == 0:
            Component.Shear = False
            Component.BeamElastic = False
        Component.Reduced = False
        Component.Incompatible = False
        Component.CrossSection = None

        #定义热部件
        Component = IBE.ActiveDocument.addObject("Thermal::Component", "Component")
        Component.Label = partName + "_THPart"
        IBEApi.AddToGroup("Thermal::ComponentGroup", "ComponentGroup1", "ThermalComponent", Component)
        reference = [(IBEApi.GetObjectByLabel(partName)[0], ("Solid1")), ]
        Component.References = reference
        Component.Material = IBEApi.GetObjectByLabel(data["Material"][partName])[0]
    except Exception as e:
        logFile.write("网格划分或创建部件[" + partName + "]:\n" + traceback.format_exc() + "\n")


# 定义约束
constraintData = data["Constraint"]
for key in constraintData:
    try:
        if constraintData[key]["label"] in labelList and "InitialTemperature" in key:
            if constraintData[key]["type"] == "0":
                ThermalApi.InitialTemperature.create(constraintData[key]["label"], True, ThermalApi.ReferenceType.Part,None, constraintData[key]["value"])
            else:
                part_list = []
                for part in constraintData[key]["location"]:
                    part_list.append([IBEApi.GetObjectByLabel(part)[0], ("Solid1")])
                ThermalApi.InitialTemperature.create(constraintData[key]["label"], False, ThermalApi.ReferenceType.Part,part_list, constraintData[key]["value"])
        elif constraintData[key]["label"] in labelList and "CommonConstraint" in key:
            geo_list = []
            for temp in constraintData[key]["location"]:
                geo_list.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
            tx = ty = tz = rx = ry = rz = False
            for i in constraintData[key]["freedom"]:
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
            obj = IBE.ActiveDocument.addObject("Structure::CommonConstrain", "CommonConstrain")
            obj.Label = constraintData[key]["label"]
            IBEApi.AddToGroup("Structure::InitialConditionGroup", "InitialCondition", "初始条件", obj)
            obj.Tx = tx
            obj.Ty = ty
            obj.Tz = tz
            obj.Rx = rx
            obj.Ry = ry
            obj.Rz = rz
            obj.References = geo_list
            obj.DOFType = 0
            obj.recompute()
    except Exception as e:
        logFile.write("创建约束条件出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 定义接触
contactData = data["Contact"]
for key in contactData:
    try:
        if contactData[key]["label"]+"_ST" in labelList:
            master_face = [IBEApi.GetObjectByLabel(contactData[key]["main"][0])[0], (contactData[key]["main"][1])]
            slaver_face = [IBEApi.GetObjectByLabel(contactData[key]["slaver"][0])[0], (contactData[key]["slaver"][1])]
            StructureApi.Tie.create(contactData[key]["label"]+"_ST", 1, StructureApi.ReferenceType.Part, master_face,
                                    StructureApi.ReferenceType.Part, slaver_face, 0, 1, 1, 1, 0, 0, 0, 1, False)
        if contactData[key]["label"] in labelList:
            master_face = [IBEApi.GetObjectByLabel(contactData[key]["main"][0])[0], (contactData[key]["main"][1])]
            slaver_face = [IBEApi.GetObjectByLabel(contactData[key]["slaver"][0])[0], (contactData[key]["slaver"][1])]
            ThermalApi.Contact.create(contactData[key]["label"], DiscretizationMethod=1,
                                      referenceType=ThermalApi.ReferenceType.Part, reference=master_face,
                                      referenceType2=ThermalApi.ReferenceType.Part, reference2=slaver_face,
                                      GapTolType=0, GapTol=0, GapConductanceType=0,
                                      GapConductance=contactData[key]["friction"], Function=None)
    except Exception as e:
        logFile.write("创建接触关系出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 定义载荷
loadData = data["Load"]
loadLibrary = knowledge["Load_Thermal"]
for key in loadData:
    try:
        if loadData[key]["label"].endswith("(Created)"):
            label = loadData[key]["label"]
        else:
            label = loadData[key]["label"]+"(Created)"
        if label in labelList:
            list_location = []
            for temp in loadData[key]["location"]:
                list_location.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
            loadInfo = findInfo(loadData[key], key, loadLibrary)
            if loadInfo is not None:
                if loadInfo["type"] == "Convection":
                    TemperatureFunction = getAmp(loadInfo["amplitude1"])
                    TimeFunction = getAmp(loadInfo["amplitude2"])
                    ThermalApi.Convection.create(loadData[key]["label"],
                                                 IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],
                                                 referenceType=ThermalApi.ReferenceType.Part, reference=list_location,
                                                 DistributeType=ThermalApi.DistributeType.Uinform,
                                                 ConvectiveHeatTransferCoefficient=loadInfo["convectionValue"],
                                                 TemperatureFunction=TemperatureFunction,
                                                 SinkTemperature=loadInfo["sinkTemperature"], TimeFunction=TimeFunction,
                                                 TimeValue=None, FunctionValue=None)
                elif loadInfo["type"] == "HeatFlux":
                    amp = getAmp(loadInfo["amplitude"])
                    value = float(loadInfo["value"])
                    if loadInfo["loadType"] == "热通量[W]":
                        loadtype = ThermalApi.Type_Flux.Total_Heat_Flux
                        value = value * 1e6
                    else:
                        loadtype = ThermalApi.Type_Flux.Heat_Flux_Density
                    ThermalApi.HeatFlux.create(loadData[key]["label"],
                                               IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],
                                               referenceType=ThermalApi.ReferenceType.Part, reference=list_location,
                                               Type=loadtype, Value=value, FunctionName=amp)
    except Exception as e:
        logFile.write("创建载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")

References = []
for name in data["Mesh"]:
    part1 = IBEApi.GetObjectByLabel(name)[0].Name
    References.append((IBE.ActiveDocument.getObject(part1), ('Solid1',)))  # 选择体

DefinitionApi.GeometrySet.create('allSolids', DefinitionApi.GeometryType.Solid, References)
ref = IBEApi.GetObjectByLabel("allSolids")[0]
App.ActiveDocument.Couple.SetReferences = ref

IBEFile = workpath+"\\"+originName+"-modify.ibe"
if os.path.exists(IBEFile):
    try:
        os.remove(IBEFile)
    except Exception as e:
        print(f"error: {e}")

IBEApi.SaveAs(IBEFile)

# 计算
getResult = True
try:
    # 计算
    CouplingApi.Compute()
except Exception as e:
    logFile.write("计算及加载结果出错:\n" + traceback.format_exc() + "\n")

logFile.flush()  # 强制把内存数据刷入文件
current_pos = logFile.tell()
if current_pos>0:
    getResult = False

logFile.close()

# 如果计算未报错，则提取结果
if getResult:
    nephogramList = ["整机变形云图","最大变形零件云图","整机温度云图","最大温度零件云图","StructureResult","热分析结果"]
    for ele in nephogramList:
        name = IBEApi.GetObjectByLabel(ele)[0].Name
        App.activeDocument().removeObject(name)

    # 加载结果
    PostApi.AddResultModel()
    # 创建变形云图
    ResultModelLabel = PostApi.getResultModelLabels()[0]
    ResultModel = IBEApi.GetObjectByLabel(ResultModelLabel)[0]
    DataSources = ResultModel.getBlockNames()
    list1 = []
    for data in DataSources:
        if "Part:" in data:
            list1.append(data)

    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel,
                             list1, '整机变形云图', False, 1.0)

    # 创建单个零件变形云图
    CaseName = ResultModel.CaseNames[0]
    TimeStep = ResultModel.getTimeSteps(CaseName)[-1]
    list1 = []
    for data in DataSources:
        if "Part:" in data:
            list1.append(data)

    listT = []
    for ele in list1:
        listTemp = []
        listTemp.append(ele)
        result = PostApi.getBlockRangePos(ResultModelLabel, 'Displacement', 0, listTemp, CaseName, TimeStep)
        listT.append(result["maxValue"])

    index_Tmax = listT.index(max(listT))
    listTemp = []
    listTemp.append(list1[index_Tmax])
    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, listTemp, '最大变形零件云图', False, 1.0)

    # 创建温度云图
    ResultModelLabel = PostApi.getResultModelLabels()[1]
    ResultModel = IBEApi.GetObjectByLabel(ResultModelLabel)[0]
    DataSources = ResultModel.getBlockNames()
    CaseName = ResultModel.CaseNames[0]
    TimeStep = ResultModel.getTimeSteps(CaseName)[-1]
    #所有零件
    list1=[]
    for data in DataSources:
        if "Part:" in data:
            list1.append(data)

    PostApi.Nephogram.create('T', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '整机温度云图', False, 1.0)

    # 最大温度零件云图
    listT = []
    for ele in list1:
        listTemp = []
        listTemp.append(ele)
        result = PostApi.getBlockRangePos(ResultModelLabel, 'T', 0, listTemp, CaseName, TimeStep)
        listT.append(result["maxValue"])

    index_Tmax = listT.index(max(listT))
    listTemp = []
    listTemp.append(list1[index_Tmax])
    PostApi.Nephogram.create('T', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, listTemp, '最大温度零件云图', False, 1.0)

    #写出结果值信息
    ResultModelLabel = PostApi.getResultModelLabels()[0]
    ResultModel = IBEApi.GetObjectByLabel(ResultModelLabel)[0]

    DataSources = ResultModel.getBlockNames()
    DataSourcesLabel = ResultModel.getBlockLabels()

    CaseName = ResultModel.CaseNames[0]
    TimeStep = ResultModel.getTimeSteps(CaseName)[-1]
    #---------------获取最大最大值及其位置-------------
    # 获取所有数据对象
    list1 = []
    for temp in DataSources:
        if "Part:" in temp:
            list1.append(temp)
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

