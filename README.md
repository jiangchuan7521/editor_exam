# 编校每日练 editor_exam v1.1.0

依据《图书编校质量差错案例》（中央宣传部出版产品质量监督检测中心 组编）制作的 Windows 每日知识测试程序。

- 单账户「静」，免密，点击即进入
- 每天 20 道单项选择题，按章节推进
- 默认每天 09:00 弹出 Windows 练习提醒，可在设置中修改时间
- 错题自动进入错题库，提供独立错题练习；连续答对 2 次移出错题库
- 累计答错次数永久保留在题目 + 账户维度上
- PDF 内容已永久结构化为本地 `book.json`，便于后续开发或入库

## 一、安装

运行 `编校每日练_安装程序_v1.1.0.exe`，点击「立即安装」。

- 安装目录：`%LOCALAPPDATA%\Programs\EditorExam\EditorExam.exe`
- 创建桌面与开始菜单快捷方式
- 自动注册计划任务 `EditorExam_DailyReminder`（每天 09:00）
- 安装包为自包含程序，目标机器无需安装 .NET 运行时

卸载：运行 `EditorExamSetup.exe --uninstall`，或删除安装目录与快捷方式。

## 二、数据文件（永久保存）

数据目录：`%LOCALAPPDATA%\EditorExam\data\`

| 文件 | 说明 |
| --- | --- |
| `book.json` | PDF 全书结构化内容（章节、节、页码、清洗后正文），首次运行自动释放 |
| `questions.json` | 题库（含答案、解析、来源页码、章节归属） |
| `state.json` | 账户、每日记录、每题答对/答错次数、错题库状态、提醒设置 |

应用内「设置 → 打开数据目录 / 导出结构化数据 / 导出学习记录」可直接取用。
另有一份结构化数据副本保存在 `C:\mageng_workspace\资料\editor_exam_data\`。

### book.json 结构

```json
{
  "schema": "editor_exam.book/1",
  "title": "图书编校质量差错案例",
  "sourceSha256": "...",
  "pageCount": 316,
  "chapters": [
    {
      "id": "ch1",
      "title": "第一章　涉及法律法规、政策规定的差错",
      "pageStart": 12,
      "pageEnd": 31,
      "sections": [
        {
          "id": "ch1-s1",
          "title": "第一节　法律法规对图书内容导向的规定",
          "pageStart": 13,
          "pageEnd": 13,
          "text": "……"
        }
      ]
    }
  ],
  "pages": [{ "page": 13, "sectionId": "ch1-s1", "text": "……" }]
}
```

说明：原 PDF 为扫描版（316 页，无文字层），正文由 Windows OCR 识别后清洗。
页码为 PDF 页码，与题库中的 `sourcePage` 一致，便于回查原文。

### state.json 关键字段

```json
{
  "currentAccount": "jing",
  "settings": { "dailyCount": 20, "reminderEnabled": true, "reminderTime": "09:00", "autoStart": true },
  "accounts": {
    "jing": {
      "name": "静",
      "stats": {
        "ch1-s1-001": { "wrongTotal": 2, "correctTotal": 3, "consecutiveCorrect": 1, "inWrongBook": true }
      },
      "daily": {
        "2026-11-29": { "questionIds": ["ch1-s1-001"], "answeredIds": [], "correct": 0, "finished": false }
      }
    }
  }
}
```

## 三、v1.1 题库范围

题库覆盖全书 12 章、48 节，共 **479 道单项选择题**。

- 第一章第一节保留 20 道精编题；
- 其余各节从原文 `〖错例〗` / `〖简析〗` 案例自动提取，按「改正写法」「词义辨析」「差错分析」三类题型生成；
- 每道题均带标准答案、简析与出处页码，答案位置均匀轮换；
- 每节最多 20 题，附录中的异形词表、人名地名表等无案例内容不单独出题；
- 升级安装时，若题库版本变化，程序会自动以新版题库替换旧题库，`state.json` 中的答题记录、错题库、统计全部保留。

## 四、构建

环境：Windows + .NET 8 SDK。

```powershell
# 应用
dotnet build src\EditorExam\EditorExam.csproj -c Release

# 发布自包含单文件
dotnet publish src\EditorExam\EditorExam.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o publish

# 安装包：先把 publish\EditorExam.exe 复制到 src\EditorExam.Setup\Resources\，
# 再构建 Setup 项目
dotnet build src\EditorExam.Setup\EditorExam.Setup.csproj -c Release
```

## 五、提醒与开机启动

- 每日提醒：Windows 计划任务 `EditorExam_DailyReminder`，命令 `EditorExam.exe --remind`；
  程序运行期间也会每 15 秒检查一次，到点弹窗。
- 开机启动：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 写入 `EditorExam.exe --tray`，
  后台常驻托盘以接收提醒。
- 修改提醒时间：应用内「设置 → 每日练习提醒」，保存后立即更新计划任务。

## 六、版本

v1.1.0（2026-11-29）：全书 12 章 48 节题库（479 题）、题干/选项清洗、题库版本自动升级。
v1.0.0（2026-11-29）：首个可用版本，第一章第一节 20 题、错题库、提醒、结构化数据。
