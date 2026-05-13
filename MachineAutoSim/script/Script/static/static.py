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
import StructureApi
import PostApi
import json

def createMat(path):
    file = open(path, 'r', encoding='utf-8')
    data = json.load(file)
    for key in data:
        MaterialObj = MaterialApi.Material.create(key)
        MaterialObj.addToMaterial(MaterialApi.MaterialType.Density, [data[key]["Density"]+'kg/m^3'])
        MaterialObj.addToMaterial(MaterialApi.MaterialType.IsotropicLinearElastic, [data[key]["ElasticModulus"]+'e9Pa', float(data[key]["PoissonRatio"])])
        MaterialObj.addToMaterial(MaterialApi.MaterialType.ITCThermalConductivity, [data[key]["Conductivity"]+'W/(m*K)'])
        MaterialObj.addToMaterial(MaterialApi.MaterialType.ECExpansion, [str(round(float(data[key]["Expansion"]),7))+' 1/K'])
        MaterialObj.addToMaterial(MaterialApi.MaterialType.SpecificHeatThermalConductivity, [data[key]["SpecificHeat"]+'J/(kg*K)'])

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

args=sys.argv
# args=["",r"D:\0post\12-chongda\wpf\workpath2\staticCase\firstCreate",r"D:\0post\12-chongda\wpf\workpath2\staticCase\firstCreate\YS7232.stp",r"D:\0post\12-chongda\wpf\workpath2\staticCase\firstCreate\YS7232.json",r"D:\0post\12-chongda\wpf\workpath2\staticCase\firstCreate\tempMat.json"]
# 知识库文件
# konwJson = r"D:\0post\12-chongda\wpf\program\MachineAutoSim\MachineAutoSim\script\Script\knowledgeLibrary.json"
konwJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\knowledgeLibrary.json"
knowledge = json.load(open(konwJson, 'r', encoding='utf-8-sig'))
# 额外的参数文件
# paraJson = r"D:\0post\12-chongda\wpf\program\MachineAutoSim\MachineAutoSim\script\Script\parameters.json"
paraJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\parameters.json"
parameters = json.load(open(paraJson, 'r', encoding='utf-8'))
#----------------------------建立/修改模型---------------------------
# 读取json文件
workpath = args[1]  # 如果是通过控制台运行，则路径用这个
# 配置的json文件
file=open(args[3], 'r', encoding='utf-8')
data = json.load(file)

# 错误日志文件
ibeName = os.path.basename(args[3]).split(".json")[0]

if not os.path.exists(workpath+"\\"+ibeName):
    os.makedirs(workpath+"\\"+ibeName)

logFile = open(workpath+"\\"+ibeName+"\\logError.txt", "w", encoding="utf-8")

IBEFile = workpath+"\\"+ibeName+".ibe"
if os.path.exists(IBEFile):
    try:
        os.remove(IBEFile)
    except Exception as e:
        print(f"error: {e}")

IBEApi.NewDocument(IBEApi.DomainType.ST, IBEApi.DimensionType.THREE_D,IBEFile)
# 导入几何
IBEApi.ImportFile(args[2], IBEApi.ImportType.STEP)

# 创建预定义函数
ampData = knowledge["Amplitude"]
for key in ampData:
    try:
        if ampData[key]["type"] =="PiecewiseLinearFunction":
            variable=[]
            functions=[]
            for ele in ampData[key]["value"]:
                variable.append(str(ele[0]))
                functions.append(str(ele[1]))
            DefinitionApi.PiecewiseLinearFunction.create(key, variable, functions)
        elif "UserDefinedFunction" in key:
            definitionData = data["Definition"][key]
            IndependentValue = 't'
            amplitude = (definitionData["max"] + definitionData["min"]) /2
            Expression = "import math\ndef UserDefinedFunction(t):\n\treturn({}*math.sin(math.pi/{}*t)+{})".format(amplitude,definitionData["period"]/2,amplitude)
            DefinitionApi.UserDefinedFunction.create(definitionData["label"], IndependentValue, Expression)
    except Exception as e:
        logFile.write("创建预定义函数出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建材料
createMat(args[4])

# 网格剖分
meshData = data["Mesh"]
for key in meshData:
    part = IBEApi.GetObjectByLabel(key)[0]
    try:
        if meshData[key]["location"]!=[""]:
            References = [(part, meshData[key]["location"])]
            MeshApi.SurfaceMeshControl.create(References, "faceControl", meshData[key]["localSize"])
        if parameters["elementOrder"]==1:
            MeshApi.MeshSingleShape(part, key + "_mesh", meshData[key]["globalSize"], parameters["minsize"]*meshData[key]["globalSize"], MeshApi.MeshFinenessType.Moderate,
                                    MeshApi.MeshElementType.LinearTetrahedron, False, False, 0.001)
        elif parameters["elementOrder"]==2:
            MeshApi.MeshSingleShape(part, key + "_mesh", meshData[key]["globalSize"],
                                    parameters["minsize"] * meshData[key]["globalSize"],
                                    MeshApi.MeshFinenessType.Moderate,
                                    MeshApi.MeshElementType.QuadraticTetrahedron, False, False, 0.001)
    except Exception as e:
        logFile.write("网格划分出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建部件
patMat = data["Material"]
for key in patMat.keys():
    try:
        StructureApi.Component3D.create(key + "_Part", StructureApi.ReferenceType.Part,
                                        [(IBEApi.GetObjectByLabel(key)[0], ("Solid1")), ], 0, False, False, False,
                                        False, False, False, 0, 1, 0, False, False,
                                        IBEApi.GetObjectByLabel(patMat[key])[0], None, 0, 1, None)
    except Exception as e:
        logFile.write("创建部件及赋予材料出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建约束
constraintData = data["Constraint"]
for key in constraintData:
    try:
        if "CommonConstrain" in key:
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
            StructureApi.CommonConstraint.create(constraintData[key]["label"], StructureApi.ReferenceType.Part,
                                                 geo_list, DOFType=StructureApi.DOFType.default, Tx=tx, Ty=ty, Tz=tz,
                                                 Rx=rx, Ry=ry, Rz=rz)
    except Exception as e:
        logFile.write("创建约束条件出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建接触
contactData = data["Contact"]
for key in contactData:
    try:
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

# 创建分析
anlysisData = data["Analysis"]
for key in anlysisData:
    try:
        if "General" in key:
            StructureApi.Static.create(anlysisData[key]["label"], anlysisData[key]["StepPeriod"], False,
                                       anlysisData[key]["InitialIncrement"], anlysisData[key]["MinimumIncrement"],
                                       anlysisData[key]["MaximumIncrement"], anlysisData[key]["NumberOfIncrement"],
                                       anlysisData[key]["OutputInterval"], 25, bool(anlysisData[key]["Nonlinear"]),
                                       1e-3, 1e-3, 1e-3, 1e-6, False)
    except Exception as e:
        logFile.write("创建分析步出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建载荷,Force,Pressure,SurfaceTraction,SpecifyDisplacement,Moment
loadData = data["Load"]
loadLibrary = knowledge["Load_Static"]
for key in loadData:
    try:
        list_location = []
        for temp in loadData[key]["location"]:
            list_location.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
        loadInfo = findInfo(loadData[key],key, loadLibrary)
        if loadInfo is not None:
            Amplitude = getAmp(loadInfo["amplitude"])
            if loadInfo["type"] == "Pressure":
                StructureApi.Pressure.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],StructureApi.ReferenceType.Part, list_location,StructureApi.DistributeType.Uinform, None, float(loadInfo["value"]) / 1000, 1, Amplitude)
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
                obj = StructureApi.SurfaceTraction.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],loadtype, StructureApi.ReferenceType.Part, list_location,None, StructureApi.DistributeType.Uinform, None,ValueX=ValueX, ValueY=ValueY, ValueZ=ValueZ, ValueXI=0.0,ValueYI=0.0, ValueZI=0.0, AmplitudeFunction=None)
                obj.Object.AmplitudeFunction = Amplitude
    except Exception as e:
        logFile.write("创建载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")

solveSetting = data["SolveSetting"]
StructureApi.OutputSettings.create(solveSetting["Label"], solveSetting["Field"], solveSetting["Processors"],StructureApi.HourGlassSiffFactor.FLASE, StructureApi.Stabilization.Constant, 0.002)

IBEApi.Save()

getResult = True
try:
    # 计算
    StructureApi.Compute()
    # 加载新结果
    PostApi.AddResultModel()
except Exception as e:
    logFile.write("计算及加载结果出错:\n" + traceback.format_exc() + "\n")

logFile.flush()  # 强制把内存数据刷入文件
current_pos = logFile.tell()
if current_pos>0:
    getResult = False

logFile.close()

# 如果计算及加载结果未报错，则提取结果
if getResult:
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

    #-------------创建整体应力应变云图-----------
    PostApi.Nephogram.create('Mises', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, list1, '整体应力云图', False, 1.0)
    PostApi.Nephogram.create('PrincipalE_Max', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, list1, '整体应变云图', False, 1.0)
    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, list1, '整体变形云图', False, 1.0)

    #---------------创建单个零件应力应变云图----------
    # 各零件的最大应力、应变、位移及其位置
    listS = []
    listE = []
    listD = []

    # 各零件的最大值及位置
    for ele in list1:
        listTemp = []
        listTemp.append(ele)
        result = PostApi.getBlockRangePos(ResultModelLabel, 'Mises', 0, listTemp, CaseName, TimeStep)
        listS.append(result["maxValue"])
        result = PostApi.getBlockRangePos(ResultModelLabel, 'PrincipalE_Max', 0, listTemp, CaseName, TimeStep)
        listE.append(result["maxValue"])
        result = PostApi.getBlockRangePos(ResultModelLabel, 'Displacement', -1, listTemp, CaseName, TimeStep)
        listD.append(result["maxValue"])

    index_Smax = listS.index(max(listS))
    listTemp = []
    listTemp.append(list1[index_Smax])
    PostApi.Nephogram.create('Mises', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, listTemp, '最大应力零件云图', False, 1.0)

    index_Emax = listE.index(max(listE))
    listTemp.clear()
    listTemp.append(list1[index_Emax])
    PostApi.Nephogram.create('PrincipalE_Max', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, listTemp, '最大应变零件云图', False, 1.0)

    index_Dmax = listD.index(max(listD))
    listTemp.clear()
    listTemp.append(list1[index_Dmax])
    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel, listTemp, '最大变形零件云图', False, 1.0)

    #---------------创建剪切面云图-------------
    PostApi.Clip.create('Mises', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '应力剪切面X方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(1.0, 0.0, 0))
    PostApi.Clip.create('Mises', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '应力剪切面Y方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(0.0, -1.0, 0))
    PostApi.Clip.create('Mises', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '应力剪切面Z方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(0.0, 0.0, 1))
    PostApi.Clip.create('PrincipalE_Max', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '应变剪切面X方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(1.0, 0.0, 0))
    PostApi.Clip.create('PrincipalE_Max', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '应变剪切面Y方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(0.0, -1.0, 0))
    PostApi.Clip.create('PrincipalE_Max', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '应变剪切面Z方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(0.0, 0.0, 1))
    PostApi.Clip.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '变形剪切面X方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(1.0, 0.0, 0))
    PostApi.Clip.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '变形剪切面Y方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(0.0, -1.0, 0))
    PostApi.Clip.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated, ResultModelLabel, list1, '变形剪切面Z方向', True, 1, IBE.Vector(0.0, 0.0, 200), IBE.Vector(0.0, 0.0, 1))


    #写出结果值信息
    f = open(workpath+"\\"+data["IbeName"]+"\\result.json", 'w', encoding='utf-8')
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

