# -*- coding: utf-8 -*-
import os,sys
import traceback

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
    if (len(data)>0):
        for mat in data:
            MaterialObj = MaterialApi.Material.create(data[mat]["Name"])
            MaterialObj.addToMaterial(MaterialApi.MaterialType.Density, [data[mat]["Density"]+'kg/m^3'])
            MaterialObj.addToMaterial(MaterialApi.MaterialType.IsotropicLinearElastic, [data[mat]["ElasticModulus"]+'e9Pa', float(data[mat]["PoissonRatio"])])
            MaterialObj.addToMaterial(MaterialApi.MaterialType.ITCThermalConductivity, [data[mat]["Conductivity"]+'W/(m*K)'])
            MaterialObj.addToMaterial(MaterialApi.MaterialType.ECExpansion, [str(round(float(data[mat]["Expansion"]),7))+' 1/K'])
            MaterialObj.addToMaterial(MaterialApi.MaterialType.SpecificHeatThermalConductivity, [data[mat]["SpecificHeat"]+'J/(kg*K)'])


def check_similarity(list1, list2):
    """
    判断两个列表的元素相同程度是否符合指定规则
    参数:
        list1: 第一个待比较的列表
        list2: 第二个待比较的列表
    返回:
        bool: 符合规则返回True，否则返回False
    """
    # 1. 计算两个列表的唯一共同元素数量（用集合去重，避免重复元素干扰计数）
    set1 = set(list1)
    set2 = set(list2)
    common_count = len(set1 & set2)  # 求交集并计算长度
    # 2. 获取两个列表的长度
    len1 = len(list1)
    len2 = len(list2)
    # 3. 根据规则判断
    # 情况1：任意一个列表长度小于3，且至少1个共同元素
    if len1 < 3 or len2 < 3:
        return common_count >= 1
    # 情况2：两个列表长度都大于3，且至少2个共同元素
    elif len1 > 3 and len2 > 3:
        return common_count >= 2
    # 情况3：其他场景（如列表长度等于3），返回False
    else:
        return False


args = sys.argv
#----------------------------建立/修改模型---------------------------
# 读取json文件
# workpath = os.path.dirname(os.path.abspath(__file__))  # 如果是用bat运行，则路径用这个
# args[1]-workpath，args[2]-原始ibe路径，args[3]-几何路径，args[4]-原始json路径，args[5]-修改的json文件路径,args[6]-替换json路径，args[7]-材料json路径
#args = ["",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace\YS7232.ibe",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace\test_Modify.step",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace\YS7232.json",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace\test_ChangePart.json",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace\YS7235.json",r"D:\0post\12-chongda\wpf\workpath\thermalCase\modifyReplace\tempMat.json"]

paraJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\parameters.json"
parameters = json.load(open(paraJson, 'r', encoding='utf-8'))
#------------------修改尺寸建模--------------------------
workpath = args[1]   # 如果是通过控制台运行，则路径用这个
#原始json
file = open(args[4], 'r', encoding='utf-8')
data = json.load(file)
#修改信息json
file1 = open(args[5], 'r', encoding='utf-8')
dataChange = json.load(file1)
#替换json
file2 = open(args[6], 'r', encoding='utf-8')
dataReplace = json.load(file2)

# 打开模型
IBEGui.activateWorkbench('StructureWorkbench')
IBEGui.activateWorkbench('ThermalWorkbench')
IBE.ConfigSet('AnalysisDimension', '3d')
IBE.ConfigSet('AnalysisDomain', 'st&th')
IBEApi.Open(args[2])

originName = os.path.basename(args[2]).split(".ibe")[0]
path1 = workpath+"\\"+originName+"-modifyReplace"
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

# 导入几何
try:
    IBEApi.ImportFile(args[3], IBEApi.ImportType.STEP)
except Exception as e:
    logFile.write("导入几何出错:\n" + traceback.format_exc() + "\n")

# 删除导入的几何里面其它几何
for obj in IBE.ActiveDocument.Objects:
    try:
        if "Part__Feature" in obj.Name and obj.Module=="Part" and obj.Label not in data["Material"].keys():
            App.activeDocument().removeObject(obj.Name)
    except Exception as e:
        logFile.write("删除其它几何出错:\n" + traceback.format_exc() + "\n")

# 划分网格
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
        logFile.write("划分网格或定义部件出错["+partName+"]:\n"+traceback.format_exc()+"\n")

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
for key in loadData:
    try:
        reference = []
        for temp in loadData[key]["location"]:
            reference.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
        if loadData[key]["label"]in labelList and "Convection" in key:
            ThermalApi.Convection.create(loadData[key]["label"],
                                         IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],
                                         referenceType=ThermalApi.ReferenceType.Part, reference=reference,
                                         DistributeType=ThermalApi.DistributeType.Uinform,
                                         ConvectiveHeatTransferCoefficient=loadData[key]["convectionValue"],
                                         TemperatureFunction=None, SinkTemperature=loadData[key]["sinkTemperature"],
                                         TimeFunction=None, TimeValue=None, FunctionValue=None)
        elif loadData[key]["label"]in labelList and "HeatFlux" in key:
            if loadData[key]["loadType"] == "1":
                loadtype = ThermalApi.Type_Flux.Total_Heat_Flux
            else:
                loadtype = ThermalApi.Type_Flux.Heat_Flux_Density
            ThermalApi.HeatFlux.create(loadData[key]["label"],
                                       IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],
                                       referenceType=ThermalApi.ReferenceType.Part, reference=reference,
                                       Type=loadtype, Value=float(loadData[key]["value"]), FunctionName=None)
    except Exception as e:
        logFile.write("创建剩余零件载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")


#---------------------替换零件-----------------------
partRemove = []
partReplace = []
for ele in dataChange["ChangePart"]:
    if ".par(remove)" in ele:
        partRemove.append(ele.split(":")[1].split(".")[0])
    elif ".par(replace)" in ele:
        partReplace.append(ele.split(":")[1].split(".")[0])

partRemain = []
for part in data["Material"]:
    if part not in partRemove:
        partRemain.append(part)

# 循环所有修改几何，获取其几何的标签及关联的对象，包括网格控制、网格划分、部件、约束、绑定、接触、载荷等
nameList = []
labelList = []
for partName in partRemove:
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

# 创建材料
try:
    createMat(args[7])
except Exception as e:
    logFile.write("创建材料出错:\n" + traceback.format_exc() + "\n")
# 重新导入几何
try:
    IBEApi.ImportFile(args[3], IBEApi.ImportType.STEP)
except Exception as e:
    logFile.write("重新导入几何出错:\n" + traceback.format_exc() + "\n")

# 删除多余的几何
partsNow = list(data["Material"].keys())
for e in partRemove:
    partsNow.remove(e)

for e in partReplace:
    partsNow.append(e)

for obj in IBE.ActiveDocument.Objects:
    if "Part__Feature" in obj.Name and obj.Module=="Part" and obj.Label not in partsNow:
        App.activeDocument().removeObject(obj.Name)

# 划分网格
for partName in partReplace:
    try:
        temp = dataReplace["Mesh"][partName]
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
        # 定义部件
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
        Component.Material = IBEApi.GetObjectByLabel(dataReplace["Material"][partName])[0]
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

        # 定义热部件
        Component = IBE.ActiveDocument.addObject("Thermal::Component", "Component")
        Component.Label = partName + "_THPart"
        IBEApi.AddToGroup("Thermal::ComponentGroup", "ComponentGroup1", "ThermalComponent", Component)
        reference = [(IBEApi.GetObjectByLabel(partName)[0], ("Solid1")), ]
        Component.References = reference
        Component.Material = IBEApi.GetObjectByLabel(dataReplace["Material"][partName])[0]
    except Exception as e:
        logFile.write("替换零件划分网格或定义部件出错["+partName+"]:\n"+traceback.format_exc()+"\n")

# 定义约束
constraintData=dataReplace["Constraint"]
for key in dataReplace["Constraint"]:
    try:
        location = dataReplace["Constraint"][key]["location"]
        geo_list = []
        for ele in location:
            if ele[0] in partReplace :
                if dataReplace["Constraint"][key] in "CommonConstraint":
                    geo_list.append([IBEApi.GetObjectByLabel(ele[0])[0], ele[1]])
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
                    obj.Label = dataReplace["Constraint"][key]["label"]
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
                elif dataReplace["Constraint"][key] in "InitialTemperature":
                    if constraintData[key]["type"] == "0":
                        ThermalApi.InitialTemperature.create(constraintData[key]["label"], True,ThermalApi.ReferenceType.Part, None,constraintData[key]["value"])
                    else:
                        geo_list.append([IBEApi.GetObjectByLabel(ele[0])[0], ele[1]])
                        ThermalApi.InitialTemperature.create(constraintData[key]["label"], False,ThermalApi.ReferenceType.Part, geo_list,constraintData[key]["value"])
    except Exception as e:
        logFile.write("替换零件定义约束出错["+key+"]:\n"+traceback.format_exc()+"\n")

# --------------定义热部分接触-------------
# 获取热模块当前的接触和绑定对象
currentConTie = []
jobObject = None
definitionObject = []
for obj in IBE.ActiveDocument.Objects:
    if "SurfaceToSurfaceContact" in obj.Name:
        currentConTie.append(obj)
    elif "HeatConductionJob" in obj.Name:
        jobObject=obj
    elif "UserDefinedFunction" in obj.Name:
        definitionObject.append(obj)

# 获得当前的热模块的接触对参考对象
currentMS = []
for obj in currentConTie:
    currentMS.append([obj.References[0][0].Label,obj.References2[0][0].Label])

# 先用自动接触补全热部分的缺失的接触对，然后把有问题的去除掉
ThermalApi.AutomaticContact()
# 得到新增的接触对
addConTie = []
for obj in IBE.ActiveDocument.Objects:
    if "SurfaceToSurfaceContact" in obj.Name or "AutomaticContact" in obj.Name:
        if obj not in currentConTie:
            addConTie.append(obj)

for obj in addConTie:
    if obj.References[0][0].Label in partRemain and obj.References2[0][0].Label in partRemain:
        App.activeDocument().removeObject(obj.Name)
        addConTie.remove(obj)

# -------------定义结构部分绑定----------
for obj in addConTie:
    StructureApi.Tie.create(obj.Label + "_ST", 1, StructureApi.ReferenceType.Part, obj.References,
                            StructureApi.ReferenceType.Part, obj.References2, 0, 1, 1, 1, 0, 0, 0, 1, False)

# 生成幅值曲线
oriAmpLabel = []
for key in data["Definition"]:
    oriAmpLabel.append(data["Definition"][key]["label"])

ampLabelModify={}
i=1
label = ""
for key in dataReplace["Definition"]:
    try:
        if dataReplace["Definition"][key]["label"] in oriAmpLabel:
            label = "ampModify"+str(len(oriAmpLabel)+i)
        else:
            label = dataReplace["Definition"][key]["label"]
        if "PiecewiseLinearFunction" in key:
            variable=[]
            functions=[]
            for i in dataReplace["Definition"][key]["variable"]:
                variable.append(str(i))
            for i in dataReplace["Definition"][key]["value"]:
                functions.append(str(i))
            DefinitionApi.PiecewiseLinearFunction.create(label, variable, functions)
            i=i+1
            ampLabelModify[dataReplace["Definition"][key]["label"]]=label
        elif "UserDefinedFunction" in key:
            definitionData = dataReplace["Definition"][key]
            IndependentValue = 't'
            amplitude = (definitionData["max"] + definitionData["min"]) /2
            Expression = "import math\ndef UserDefinedFunction{}_Modify(t):\n\treturn({}*math.sin(math.pi/{}*t)+{})".format(i,amplitude,definitionData["period"]/2,amplitude)
            DefinitionApi.UserDefinedFunction.create(label, IndependentValue, Expression)
            i=i+1
            ampLabelModify[dataReplace["Definition"][key]["label"]] = label
    except Exception as e:
        logFile.write("创建幅值曲线或函数出错[" + key + "]:\n" + traceback.format_exc() + "\n")


# 定义载荷
# 先把载荷中属于剩余零件的载荷条件创建好
loadData = data["Load"]
for key in loadData:
    try:
        reference = []
        for temp in loadData[key]["location"]:
            if temp[0] in partRemain:
                reference.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
        if reference!=[]:
            if loadData[key]["label"]in labelList and "Convection" in key:
                ThermalApi.Convection.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],referenceType=ThermalApi.ReferenceType.Part, reference=reference,DistributeType=ThermalApi.DistributeType.Uinform,ConvectiveHeatTransferCoefficient=loadData[key]["convectionValue"],TemperatureFunction=None, SinkTemperature=loadData[key]["sinkTemperature"],TimeFunction=None, TimeValue=None, FunctionValue=None)
            elif loadData[key]["label"]in labelList and "HeatFlux" in key:
                if loadData[key]["loadType"] == "1":
                    loadtype = ThermalApi.Type_Flux.Total_Heat_Flux
                else:
                    loadtype = ThermalApi.Type_Flux.Heat_Flux_Density
                ThermalApi.HeatFlux.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],referenceType=ThermalApi.ReferenceType.Part, reference=reference,Type=loadtype, Value=float(loadData[key]["value"]), FunctionName=None)
    except Exception as e:
        logFile.write("剩余零件创建载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 创建替换零件相关的载荷
loadData = dataReplace["Load"]
for key in loadData:
    try:
        reference = []
        for temp in loadData[key]["location"]:
            if temp[0] in partReplace:
                reference.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
        if reference!=[]:
            if loadData[key]["label"]in labelList and "Convection" in key:
                ThermalApi.Convection.create(loadData[key]["label"],jobObject,referenceType=ThermalApi.ReferenceType.Part, reference=reference,DistributeType=ThermalApi.DistributeType.Uinform,ConvectiveHeatTransferCoefficient=loadData[key]["convectionValue"],TemperatureFunction=None, SinkTemperature=loadData[key]["sinkTemperature"],TimeFunction=None, TimeValue=None, FunctionValue=None)
            elif loadData[key]["label"]in labelList and "HeatFlux" in key:
                if loadData[key]["loadType"] == "1":
                    loadtype = ThermalApi.Type_Flux.Total_Heat_Flux
                else:
                    loadtype = ThermalApi.Type_Flux.Heat_Flux_Density
                ThermalApi.HeatFlux.create(loadData[key]["label"],jobObject,referenceType=ThermalApi.ReferenceType.Part, reference=reference,Type=loadtype, Value=float(loadData[key]["value"]), FunctionName=None)
    except Exception as e:
        logFile.write("替换零件创建载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")


References = []
for name in partsNow:
    References.append((IBEApi.GetObjectByLabel(name)[0], ('Solid1',)))

DefinitionApi.GeometrySet.create('allSolids',DefinitionApi.GeometryType.Solid, References)
ref = IBEApi.GetObjectByLabel("allSolids")[0]
App.ActiveDocument.Couple.SetReferences = ref


IBEFile = workpath+"\\"+originName+"-modifyReplace.ibe"
if os.path.exists(IBEFile):
    try:
        os.remove(IBEFile)
    except Exception as e:
        print(f"error: {e}")

IBEApi.SaveAs(IBEFile)

# 计算
getResult = True
try:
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
    # 删除旧结果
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
    f = open(workpath+"\\"+originName+"-modifyReplace\\result.json", 'w', encoding='utf-8')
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

