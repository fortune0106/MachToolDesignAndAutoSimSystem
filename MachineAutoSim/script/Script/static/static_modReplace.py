# -*- coding: utf-8 -*-
import os,sys
import traceback

import IBEGui
IBEGui.showMainWindow()  # 如果用bat运行，则保留此行，如果打开软件在控制台运行，则注释此行
import IBEApi
import MeshApi
import DefinitionApi
import MaterialApi
import StructureApi
import PostApi
import json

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
# args = ["",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace\YS7232.ibe",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace\YS7232_Modify.step",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace\YS7232.json",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace\YS7232_ChangePart.json",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace\test_01.json",r"D:\0post\12-chongda\wpf\workpath2\staticCase\modifyReplace\tempMat.json"]
# konwJson =r"D:\0post\12-chongda\wpf\program\MachineAutoSim\MachineAutoSim\script\Script\knowledgeLibrary.json"
konwJson = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+"\\knowledgeLibrary.json"
knowledge = json.load(open(konwJson, 'r', encoding='utf-8-sig'))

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
IBE.ConfigSet('AnalysisDimension', '3d')
IBE.ConfigSet('AnalysisDomain', 'st')
IBEApi.Open(args[2])

originName = os.path.basename(args[2]).split(".ibe")[0]
path1 = workpath+"\\"+originName+"-modifyReplace"
# 错误日志文件
if not os.path.exists(path1):
    os.makedirs(path1)

logFile = open(path1+"\\logError.txt", "w", encoding="utf-8")

# 获取修改尺寸的零件列表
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

# 删除与所有修改几何的零件相关的对象
for name in nameList:
    App.activeDocument().removeObject(name)

# 导入几何
try:
    IBEApi.ImportFile(args[3], IBEApi.ImportType.STEP)
except Exception as e:
    logFile.write("导入几何出错:\n" + traceback.format_exc() + "\n")

# 删除导入的几何里面其它几何
for obj in IBE.ActiveDocument.Objects:
    if "Part__Feature" in obj.Name and obj.Module=="Part" and obj.Label not in data["Material"].keys():
        App.activeDocument().removeObject(obj.Name)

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
        logFile.write("修改尺寸网格划分或创建部件出错[" + key + "]:\n" + traceback.format_exc() + "\n")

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
        logFile.write("创建修改尺寸零件约束条件出错["+key+"]:\n"+traceback.format_exc()+"\n")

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
        logFile.write("创建修改尺寸零件接触关系出错[" + key + "]:\n" + traceback.format_exc() + "\n")

# 定义载荷
loadData = data["Load"]
loadLibrary = knowledge["Load_Static"]
for key in loadData:
    try:
        if loadData[key]["label"].endswith("(Created)"):
            label = loadData[key]["label"]
        else:
            label = loadData[key]["label"] + "(Created)"
        if label in labelList:
            list_location = []
            for temp in loadData[key]["location"]:
                list_location.append([IBEApi.GetObjectByLabel(temp[0])[0], temp[1]])
            loadInfo = findInfo(loadData[key],key, loadLibrary)
            if loadInfo is not None:
                Amplitude = getAmp(loadInfo["amplitude"])
                if loadInfo["type"] == "Pressure":
                    StructureApi.Pressure.create(loadData[key]["label"],IBEApi.GetObjectByLabel(loadData[key]["stepName"])[0],StructureApi.ReferenceType.Part, list_location,StructureApi.DistributeType.Uinform, None,float(loadInfo["value"]) / 1000, 1, Amplitude)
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


#---------------------替换零件-----------------------
partRemove = []
partReplace = []
for ele in dataChange["ChangePart"]:
    if ele.endswith(".par(remove)"):
        partRemove.append(ele.split(":")[1].split(".")[0])
    elif ele.endswith(".par(replace)"):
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

# 导入几何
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
meshData = dataReplace["Mesh"]
for key in partReplace:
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
        StructureApi.Component3D.create(key + "_Part", StructureApi.ReferenceType.Part,[(IBEApi.GetObjectByLabel(key)[0], ("Solid1")), ], 0, False, False, False, False, False, False, 0, 1, 0, False, False,IBEApi.GetObjectByLabel(dataReplace["Material"][key])[0], None, 0, 1, None)
    except Exception as e:
        logFile.write("替换零件网格划分或创建部件出错[" + key + "]:\n" + traceback.format_exc() + "\n")

# 定义约束
for key in dataReplace["Constraint"]:
    try:
        location = dataReplace["Constraint"][key]["location"]
        geo_list = []
        for ele in location:
            if ele[0] in partReplace:
                geo_list.append([IBEApi.GetObjectByLabel(ele[0])[0], ele[1]])
                tx = ty = tz = rx = ry = rz = False
                for i in dataReplace["Constraint"][key]["freedom"]:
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
                StructureApi.CommonConstraint.create(dataReplace["Constraint"][key]["label"], StructureApi.ReferenceType.Part,geo_list, DOFType=StructureApi.DOFType.default, Tx=tx, Ty=ty, Tz=tz,Rx=rx, Ry=ry, Rz=rz)
    except Exception as e:
        logFile.write("替换零件定义约束出错["+key+"]:\n"+traceback.format_exc()+"\n")

# 定义接触
replaceContact = dataReplace["Contact"]
for key in replaceContact:
    try:
        if replaceContact[key]["main"][0] in partReplace and replaceContact[key]["slaver"][0] in partReplace:
            master_face = [IBEApi.GetObjectByLabel(replaceContact[key]["main"][0])[0], (replaceContact[key]["main"][1])]
            slaver_face = [IBEApi.GetObjectByLabel(replaceContact[key]["slaver"][0])[0], (replaceContact[key]["slaver"][1])]
            if "Tie" in key:
                StructureApi.Tie.create(replaceContact[key]["label"], 1, StructureApi.ReferenceType.Part, master_face, StructureApi.ReferenceType.Part, slaver_face, 0,replaceContact[key]["normalInfluence"], 1, 1, 0, 0, 0, 1, False)
            elif "SurfaceToSurfaceContact" in key or "AutomaticContact" in key:
                StructureApi.ContactFF.create(replaceContact[key]["label"], StructureApi.ReferenceType.Part, master_face,StructureApi.ReferenceType.Part, slaver_face, 1, 2, 0, 0.0, 0,replaceContact[key]["friction"], 1.0, 1000, 1, 0.05, 0, 0, 0, 0.01, 0.01,0.000001, 4, 1, 1e6, 0, 0, 0, 0, 0.0, 0, 0.0, 1, 5.0, 0.1)
    except Exception as e:
        logFile.write("替换零件创建接触关系出错[" + key + "]:\n" + traceback.format_exc() + "\n")

# 获取当前的接触和绑定对象
currentConTie = []
jobObject = None
for obj in IBE.ActiveDocument.Objects:
    if "ContactFF" in obj.Name or "Tie" in obj.Name:
        currentConTie.append(obj)
    elif "StaticJob" in obj.Name:
        jobObject = obj

# 进行自动绑定，然后获取新增的绑定对象
StructureApi.AutomaticTie()
addConTie = []
for obj in IBE.ActiveDocument.Objects:
    if "ContactFF" in obj.Name or "Tie" in obj.Name:
        if obj not in currentConTie:
            addConTie.append(obj)

# 删除新增中间重复的对象,有些接触或绑定对象在原先的装配体中没有，用自动接触后，可能会出现，也需要进行删除
currentMS = []
for obj in currentConTie:
    currentMS.append([obj.References[0][0].Label,obj.References2[0][0].Label])

addRemainConTie = []
for obj in addConTie:
    if [obj.References[0][0].Label,obj.References2[0][0].Label] in currentMS or [obj.References2[0][0].Label,obj.References[0][0].Label] in currentMS:
        App.activeDocument().removeObject(obj.Name)
    elif obj.References[0][0].Label in partRemain and obj.References2[0][0].Label in partRemain:
        App.activeDocument().removeObject(obj.Name)
    else:
        addRemainConTie.append(obj)

friction = 0
for key in replaceContact.keys():
    if "Contact" in key:
        friction = replaceContact[key]["friction"]
    break

# 对新增的剩余对象进行循环判断，如果是接触，则改为接触对
for obj in addRemainConTie:
    try:
        similarity1 = False
        similarity2 = False
        if obj.References[0][0].Label in partRemain and obj.References2[0][0].Label in partReplace:
            for ele in data["Contact"]:
                if "Contact" in ele:
                    if obj.References[0][0].Label == data["Contact"][ele]["main"][0]:
                        similarity1 = check_similarity(obj.References[0][1],data["Contact"][ele]["main"][1])
                    elif obj.References[0][0].Label == data["Contact"][ele]["slaver"][0]:
                        similarity1 = check_similarity(obj.References[0][1],data["Contact"][ele]["slaver"][1])
            for ele in dataReplace["Contact"]:
                if "Contact" in ele:
                    if obj.References2[0][0].Label == dataReplace["Contact"][ele]["main"][0]:
                        similarity2 = check_similarity(obj.References2[0][1],dataReplace["Contact"][ele]["main"][1])
                    elif obj.References2[0][0].Label == dataReplace["Contact"][ele]["slaver"][0]:
                        similarity2 = check_similarity(obj.References2[0][1],dataReplace["Contact"][ele]["slaver"][1])
        elif obj.References2[0][0].Label in partRemain and obj.References[0][0].Label in partReplace:
            for ele in data["Contact"]:
                if "Contact" in ele:
                    if obj.References2[0][0].Label == data["Contact"][ele]["main"][0]:
                        similarity1 = check_similarity(obj.References2[0][1], data["Contact"][ele]["main"][1])
                    elif obj.References2[0][0].Label == data["Contact"][ele]["slaver"][0]:
                        similarity1 = check_similarity(obj.References2[0][1], data["Contact"][ele]["slaver"][1])
            for ele in dataReplace["Contact"]:
                if "Contact" in ele:
                    if obj.References[0][0].Label == dataReplace["Contact"][ele]["main"][0]:
                        similarity2 = check_similarity(obj.References[0][1], dataReplace["Contact"][ele]["main"][1])
                    elif obj.References[0][0].Label == dataReplace["Contact"][ele]["slaver"][0]:
                        similarity2 = check_similarity(obj.References[0][1], dataReplace["Contact"][ele]["slaver"][1])
        if similarity1 or similarity2:
            StructureApi.ContactFF.create("contact", StructureApi.ReferenceType.Part, obj.References,StructureApi.ReferenceType.Part, obj.References2, 1, 2, 0, 0.0, 0,friction, 1.0, 1000, 1, 0.05, 0, 0, 0, 0.01, 0.01, 0.000001, 4, 1, 1e6, 0, 0, 0, 0, 0.0, 0, 0.0, 1, 5.0, 0.1)
            App.activeDocument().removeObject(obj.Name)
    except Exception as e:
        logFile.write("对新增的接触关系处理出错[" + obj + "]:\n" + traceback.format_exc() + "\n")

for key in dataReplace["Definition"]:
    try:
        if "PiecewiseLinearFunction" in key:
            variable=[]
            functions=[]
            for i in data["Definition"][key]["variable"]:
                variable.append(str(i))
            for i in data["Definition"][key]["value"]:
                functions.append(str(i))
            DefinitionApi.PiecewiseLinearFunction.create(data["Definition"][key]["label"], variable, functions)
        elif "UserDefinedFunction" in key:
            definitionData = data["Definition"][key]
            IndependentValue = 't'
            amplitude = (definitionData["max"] + definitionData["min"]) /2
            Expression = "import math\ndef UserDefinedFunction(t):\n\treturn({}*math.sin(math.pi/{}*t)+{})".format(amplitude,definitionData["period"]/2,amplitude)
            DefinitionApi.UserDefinedFunction.create(definitionData["label"], IndependentValue, Expression)
    except Exception as e:
        logFile.write("创建幅值曲线或函数出错[" + key + "]:\n" + traceback.format_exc() + "\n")

# 定义载荷
loadData = dataReplace["Load"]
loadLibrary = knowledge["Load_Static"]
for key in loadData:
    try:
        location = loadData[key]["location"]
        list_location = []
        loadInfo=None
        for ele in location:
            if ele[0] in partReplace:
                list_location.append([IBEApi.GetObjectByLabel(ele[0])[0], ele[1]])
        loadInfo = findInfo(location[0][0],key, loadLibrary)
        if len(list_location)>0 and loadInfo is not None:
            Amplitude = getAmp(loadInfo["amplitude"])
            if loadInfo["type"] == "Pressure":
                StructureApi.Pressure.create(loadData[key]["label"],jobObject,StructureApi.ReferenceType.Part, list_location,StructureApi.DistributeType.Uinform, None,float(loadInfo["value"]) /1000, 1,Amplitude)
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
                obj=StructureApi.SurfaceTraction.create(loadData[key]["label"],jobObject, loadtype,StructureApi.ReferenceType.Part, list_location, None,StructureApi.DistributeType.Uinform, None,ValueX=ValueX, ValueY=ValueY,ValueZ=ValueZ, ValueXI=0.0, ValueYI=0.0,ValueZI=0.0,AmplitudeFunction=Amplitude)
                obj.Object.AmplitudeFunction = Amplitude
    except Exception as e:
        logFile.write("创建载荷出错["+key+"]:\n"+traceback.format_exc()+"\n")

IBEFile = workpath+"\\"+originName+"-modifyReplace.ibe"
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
    logFile.write("计算及加载结果出错:\n" + traceback.format_exc() + "\n")

logFile.flush()  # 强制把内存数据刷入文件
current_pos = logFile.tell()
if current_pos>0:
    getResult = False

logFile.close()

# 如果计算未报错，则提取结果
if getResult:
    # 删除旧结果
    nephogramList = ["整体应力云图","整体应变云图","整体变形云图","最大应力零件云图","最大应变零件云图","最大变形零件云图","应力剪切面X方向","应力剪切面Y方向","应力剪切面Z方向","应变剪切面X方向","应变剪切面Y方向","应变剪切面Z方向","变形剪切面X方向","变形剪切面Y方向","变形剪切面Z方向","StructureResult"]
    for ele in nephogramList:
        name = IBEApi.GetObjectByLabel(ele)[0].Name
        App.activeDocument().removeObject(name)

    # 加载新结果
    PostApi.AddResultModel()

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

