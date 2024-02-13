import json

class LocalizedObject:
    pass
    
class LocalizedObjectContainer:
    def toJSON(self):
        return json.dumps(self, default=lambda o: o.__dict__, sort_keys=True, indent=4)


lang_en = []
lang_cn = []
lang_cntr = []
lang_jp = []
lang_id = []

with open("OshiOshiPunchLocalization-Sheet1.tsv", encoding="utf-8", mode="r") as file:
    isFirst = True
    for line in file.readlines():
        if isFirst:
            isFirst = False
            continue

        splitLines = line.split('\t')
        splitLines[-1] = splitLines[-1][0:-1]
        key = splitLines[0]

        enObj = LocalizedObject()
        enObj.Key = key
        enObj.Value = splitLines[1]
        lang_en.append(enObj)

        cnObj = LocalizedObject()
        cnObj.Key = key
        cnObj.Value = splitLines[2]
        lang_cn.append(cnObj)

        cntrObj = LocalizedObject()
        cntrObj.Key = key
        cntrObj.Value = splitLines[3]
        lang_cntr.append(cntrObj)

        jpObj = LocalizedObject()
        jpObj.Key = key
        jpObj.Value = splitLines[4]
        lang_jp.append(jpObj)

        idObj = LocalizedObject()
        idObj.Key = key
        idObj.Value = splitLines[5]
        lang_id.append(idObj)

    container_en = LocalizedObjectContainer()   #English
    container_cn = LocalizedObjectContainer()   #Chinese
    container_cntr = LocalizedObjectContainer() #Chinese Traditional
    container_jp = LocalizedObjectContainer()   #Japanese
    container_id = LocalizedObjectContainer()   #Indonesian

    container_en.KeyValueList = lang_en
    container_cn.KeyValueList = lang_cn
    container_cntr.KeyValueList = lang_cntr
    container_jp.KeyValueList = lang_jp
    container_id.KeyValueList = lang_id

    file_en = open("local_en.json", encoding="utf-8", mode='w')
    file_en.write(container_en.toJSON())
    file_en.close()

    file_cn = open("local_cn.json", encoding="utf-8", mode='w')
    file_cn.write(container_cn.toJSON())
    file_cn.close()

    file_cntr = open("local_cntr.json", encoding="utf-8", mode='w')
    file_cntr.write(container_cntr.toJSON())
    file_cntr.close()

    file_jp = open("lang_jp.json", encoding="utf-8", mode='w')
    file_jp.write(container_jp.toJSON())
    file_jp.close()

    file_id = open("lang_id.json", encoding="utf-8", mode='w')
    file_id.write(container_id.toJSON())
    file_id.close()
