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


def createMat(path):
    file = open(path, 'r', encoding='utf-8')
    data = json.load(file)
    if len(data) > 0:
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
konwJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\knowledgeLibrary.json"
knowledge = json.load(open(konwJson, 'r', encoding='utf-8-sig'))
# 额外的参数文件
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

IBEApi.NewDocument(IBEApi.DomainType.STTH, IBEApi.DimensionType.THREE_D,IBEFile)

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
    try:
        part = IBEApi.GetObjectByLabel(key)[0]
        if meshData[key]["location"] != [""]:
            References = [(part, meshData[key]["location"])]
            MeshApi.SurfaceMeshControl.create(References, "faceControl", meshData[key]["localSize"])
        if parameters["elementOrder"] == 1:
            MeshApi.MeshSingleShape(part, key + "_mesh", meshData[key]["globalSize"],
                                    parameters["minsize"] * meshData[key]["globalSize"],
                                    MeshApi.MeshFinenessType.Moderate,
                                    MeshApi.MeshElementType.LinearTetrahedron, False, False, 0.001)
        elif parameters["elementOrder"] == 2:
            MeshApi.MeshSingleShape(part, key + "_mesh", meshData[key]["globalSize"],
                                    parameters["minsize"] * meshData[key]["globalSize"],
                                    MeshApi.MeshFinenessType.Moderate,
                                    MeshApi.MeshElementType.QuadraticTetrahedron, False, False, 0.001)
    except Exception:
        logFile.write("网格划分出错["+key+"]:\n"+traceback.format_exc()+"\n")

# ------------------------结构部分----------------------------
# 创建部件
# Gui.setActiveDomain(App.activeDocument().StructureWorkbench)
patMat = data["Material"]
for key in patMat.keys():
    try:
        StructureApi.Component3D.create(key + "_STPart", StructureApi.ReferenceType.Part,
                                        [(IBEApi.GetObjectByLabel(key)[0], ("Solid1")), ], 0, False, False, False,
                                        False, False, False, 0, 1, 0, False, False,
                                        IBEApi.GetObjectByLabel(patMat[key])[0], None, 0, 1, None)
    except Exception:
        logFile.write("创建结构部件及赋予材料出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建约束
constraintData = data["Constraint"]
for key in constraintData:
    try:
        if "CommonConstraint" in key:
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
    except Exception:
        logFile.write("创建结构约束条件出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建接触
contactData = data["Contact"]
for key in contactData:
    try:
        master_face = [IBEApi.GetObjectByLabel(contactData[key]["main"][0])[0], (contactData[key]["main"][1])]
        slaver_face = [IBEApi.GetObjectByLabel(contactData[key]["slaver"][0])[0], (contactData[key]["slaver"][1])]
        StructureApi.Tie.create(contactData[key]["label"]+"_ST", 1, StructureApi.ReferenceType.Part, master_face,
                                StructureApi.ReferenceType.Part, slaver_face, 0, 1, 1, 1, 0, 0, 0, 1, False)
    except Exception:
        logFile.write("创建结构接触关系出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建分析
anlysisData = data["Analysis"]
for key in anlysisData:
    try:
        if "ThermalStep" in key:
            StructureApi.QuasiStatic.create(label="quadStatic", StepPeriod=anlysisData[key]["StepPeriod"],
                                            IncrementControl=False,
                                            InitialIncrement=anlysisData[key]["InitialIncrement"],
                                            MinimumIncrement=anlysisData[key]["MinimumIncrement"],
                                            MaximumIncrement=anlysisData[key]["MaximumIncrement"],
                                            NumberOfIncrement=anlysisData[key]["NumberOfIncrement"],
                                            OutputInterval=anlysisData[key]["OutputInterval"],
                                            GeometricNonlinear=False,
                                            DisplacementRatio=1e-3, RotationRatio=1e-3, ForceResidualRatio=1e-3,
                                            AbsResidualConvTol=1e-6, LinearPredicted=True)
    except Exception:
        logFile.write("创建结构分析步出错["+key+"]:\n"+traceback.format_exc()+"\n")


# ------------------------------热部分------------------------------
# Gui.setActiveDomain(App.activeDocument().ThermalWorkbench)
# 创建部件
for key in patMat.keys():
    try:
        Component = IBE.ActiveDocument.addObject("Thermal::Component", "Component")
        Component.Label = key + "_THPart"
        IBEApi.AddToGroup("Thermal::ComponentGroup", "ComponentGroup1", "ThermalComponent", Component)
        reference = [(IBEApi.GetObjectByLabel(key)[0], ("Solid1")), ]
        Component.References = reference
        Component.Material = IBEApi.GetObjectByLabel(patMat[key])[0]
    except Exception:
        logFile.write("创建热部件并赋予材料出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建初始条件
constraintData = data["Constraint"]
initialCondition = IBE.activeDocument().addObject("Thermal::InitialConditionGroup", "InitialCondition1")
initialCondition.Label="初始条件1"
# InitialConditionGroup = ThermalApi.InitialConditionGroup.create("初始条件")
for key in constraintData:
    try:
        if "InitialTemperature" in key:
            if constraintData[key]["type"] == "0":
                obj = IBE.ActiveDocument.addObject("Thermal::InitialTemperature", "InitialTemperature")
                obj.Label = constraintData[key]["label"]
                IBEApi.AddToGroup("Thermal::InitialCondition", "InitialCondition1", "初始条件1", obj)
                obj.IsWholeModel = True
                obj.References = None
                obj.Value = constraintData[key]["value"]
            else:
                part_list = []
                for part in constraintData[key]["location"]:
                    part_list.append([IBEApi.GetObjectByLabel(part)[0], ("Solid1")])
                obj = IBE.ActiveDocument.addObject("Thermal::InitialTemperature", "InitialTemperature")
                obj.Label = constraintData[key]["label"]
                IBEApi.AddToGroup("Thermal::InitialCondition", "InitialCondition1", "初始条件1", obj)
                obj.IsWholeModel = False
                obj.References = part_list
                obj.Value = constraintData[key]["value"]
    except Exception:
        logFile.write("创建热约束条件出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建接触
contactData = data["Contact"]
for key in contactData:
    try:
        master_face = [IBEApi.GetObjectByLabel(contactData[key]["main"][0])[0], (contactData[key]["main"][1])]
        slaver_face = [IBEApi.GetObjectByLabel(contactData[key]["slaver"][0])[0], (contactData[key]["slaver"][1])]
        if "SurfaceToSurfaceContact" in key or "AutomaticContact" in key or "Tie" in key:
            ThermalApi.Contact.create(contactData[key]["label"], DiscretizationMethod=1,
                                      referenceType=ThermalApi.ReferenceType.Part, reference=master_face,
                                      referenceType2=ThermalApi.ReferenceType.Part, reference2=slaver_face,
                                      GapTolType=0, GapTol=0, GapConductanceType=0,
                                      GapConductance=contactData[key]["friction"], Function=None)
    except Exception:
        logFile.write("创建热接触关系出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建分析
anlysisData = data["Analysis"]
iniStep = 0
maxStep = 0
for key in anlysisData:
    try:
        if "ThermalStep" in key:
            iniStep = anlysisData[key]["InitialIncrement"]
            maxStep = anlysisData[key]["StepPeriod"]
            ThermalApi.Step.create(anlysisData[key]["label"], Type=anlysisData[key]["Type"], LinkToLastStep=True,
                                   StepPeriod=anlysisData[key]["StepPeriod"], IncrementControl=True,
                                   InitialIncrement=anlysisData[key]["InitialIncrement"],
                                   MinimumIncrement=anlysisData[key]["MinimumIncrement"],
                                   MaximumIncrement=anlysisData[key]["MaximumIncrement"],
                                   NumberOfIncrement=anlysisData[key]["NumberOfIncrement"],
                                   OutputInterval=anlysisData[key]["OutputInterval"], NumberOfContactIter=25,
                                   Nonlinear=bool(anlysisData[key]["Nonlinear"]), TemperatureRatio=1e-3)
    except Exception:
        logFile.write("创建热分析步出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建载荷,温度、对流、辐射、热生成率、热流密度
loadData = data["Load"]
loadLibrary = knowledge["Load_Thermal"]
for key in loadData:
    try:
        list_location = []
        for temp in loadData[key]["location"]:
            list_location.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
        loadInfo = findInfo(loadData[key],key, loadLibrary)
        if loadInfo is not None:
            if loadInfo["type"] == "Convection":
                TemperatureFunction = getAmp(loadInfo["amplitude1"])
                TimeFunction = getAmp(loadInfo["amplitude2"])
                ThermalApi.Convection.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],referenceType=ThermalApi.ReferenceType.Part, reference=list_location,DistributeType=ThermalApi.DistributeType.Uinform,ConvectiveHeatTransferCoefficient=loadInfo["convectionValue"],TemperatureFunction=TemperatureFunction, SinkTemperature=loadInfo["sinkTemperature"],TimeFunction=TimeFunction, TimeValue=None, FunctionValue=None)
            elif loadInfo["type"] == "HeatFlux":
                amp = getAmp(loadInfo["amplitude"])
                value = float(loadInfo["value"])
                if loadInfo["loadType"] == "热通量[W]":
                    loadtype = ThermalApi.Type_Flux.Total_Heat_Flux
                    value = value*1e6
                else:
                    loadtype = ThermalApi.Type_Flux.Heat_Flux_Density
                ThermalApi.HeatFlux.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],referenceType=ThermalApi.ReferenceType.Part, reference=list_location,Type=loadtype, Value=value, FunctionName=amp)
    except Exception:
        logFile.write("创建热载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")

try:
    References = []
    for name in data["Mesh"]:
        part1 = IBEApi.GetObjectByLabel(name)[0].Name
        References.append((IBE.ActiveDocument.getObject(part1), ('Solid1',)))  # 选择体

    DefinitionApi.GeometrySet.create('allSolids', DefinitionApi.GeometryType.Solid, References)
    App.activeDocument().addObject("Coupling::CouplingSetting", "CouplingSetting")
    App.ActiveDocument.ActiveObject.Label = "耦合设置"

    App.activeDocument().Coupling.Group += [App.activeDocument().CouplingSetting]
    App.activeDocument().addObject("Coupling::Couple", "Couple")
    App.ActiveDocument.ActiveObject.Label = "耦合"

    App.ActiveDocument.Couple.Solver1 = 'ThermalWorkbench'
    App.ActiveDocument.Couple.Solver2 = 'StructureWorkbench'
    App.ActiveDocument.Couple.SolverName = 'Couple'
    App.ActiveDocument.Couple.coupleTemplateName = '准静力分析-热'

    # reference=[IBEApi.GetObjectByLabel("Box"),("Solid1")]
    # App.ActiveDocument.Couple.References = reference
    ref = IBEApi.GetObjectByLabel("allSolids")[0]
    App.ActiveDocument.Couple.SetReferences = ref
    App.ActiveDocument.Couple.ComputeMethod = 1
    App.ActiveDocument.Couple.ComputeProperty = 1
    App.ActiveDocument.Couple.TimeStep = iniStep
    App.ActiveDocument.Couple.MaxTime = maxStep
    App.ActiveDocument.Couple.SelectionType = 8
    App.ActiveDocument.Couple.SteadyOrTransient = 0
    App.ActiveDocument.Couple.Heatflux = False
    App.ActiveDocument.Couple.Temperature = False
    App.ActiveDocument.Couple.FluidOnStructure = False
    App.ActiveDocument.Couple.StructureInFluid = False
    App.ActiveDocument.Couple.AutoCreateSet = True
    App.ActiveDocument.Couple.PowerLossInThermal = False
    App.ActiveDocument.Couple.TempDistriInMagnetic = False
    App.ActiveDocument.Couple.TempToMagneticInterval = 1.0000000000
    App.ActiveDocument.Couple.TransMagneticStartTime = 0.0000000000
    App.ActiveDocument.Couple.TransMagneticEndTime = 5.0000000000
    App.ActiveDocument.Couple.Output = 0

    App.ActiveDocument.CouplingSetting.Couples = App.ActiveDocument.CouplingSetting.Couples + [
        App.activeDocument().Couple]
except Exception:
    logFile.write("创建热力耦合出错:\n" + traceback.format_exc() + "\n")

IBEApi.Save()

getResult = True
try:
    # 计算
    CouplingApi.Compute()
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
    # 创建变形云图
    ResultModelLabel = PostApi.getResultModelLabels()[0]
    ResultModel = IBEApi.GetObjectByLabel(ResultModelLabel)[0]
    DataSources = ResultModel.getBlockNames()
    list1 = []
    for temp in DataSources:
        if "Part:" in temp:
            list1.append(temp)

    PostApi.Nephogram.create('Displacement', -1, PostApi.SurfaceStyle.WithEdge, PostApi.FillStyle.Interpolated,
                             ResultModelLabel,
                             list1, '整机变形云图', False, 1.0)

    # 创建单个零件变形云图
    CaseName = ResultModel.CaseNames[0]
    TimeStep = ResultModel.getTimeSteps(CaseName)[-1]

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
    # f = open(r"D:\0post\12-chongda\wpf\workpath\implicitCase\modify\result.json", 'w', encoding='utf-8')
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



