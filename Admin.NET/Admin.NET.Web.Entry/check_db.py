import sqlite3
import json

db_path = r'd:\程序\TRAE项目\Admin.NET\Admin.NET\Admin.NET.Web.Entry\Admin.NET.db'
conn = sqlite3.connect(db_path)

result = conn.execute("SELECT id, name, paramConfig FROM sys_report").fetchall()
print("Current data:")
for row in result:
    print(f"ID: {row[0]}")
    print(f"Name: {row[1]}")
    try:
        parsed = json.loads(row[2])
        for p in parsed:
            print(f"  defaultRange: {p.get('defaultRange')}")
            print(f"  lockRange: {p.get('lockRange')}")
    except:
        print(f"  ParamConfig (raw): {row[2]}")
    print()

conn.close()
