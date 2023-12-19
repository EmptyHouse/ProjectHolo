import json

class LocalizedObject:
    pass
    
class LocalizedObjectContainer:
    def toJSON(self):
        return json.dumps(self, default=lambda o: o.__dict__, sort_keys=True, indent=4)


lang_en = []
lang_cn = []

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

    container_en = LocalizedObjectContainer()
    container_cn = LocalizedObjectContainer()

    container_en.KeyValueList = lang_en
    container_cn.KeyValueList = lang_cn

    file_en = open("local_en.json", 'w')
    file_en.write(container_en.toJSON())
    file_en.close()

    file_cn = open("local_cn.json", encoding="utf-8", mode='w')
    file_cn.write(container_cn.toJSON())
    file_cn.close()
