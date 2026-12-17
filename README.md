# Obsidian 笔记备份管理

在 Windows 上管理 learning-notes 的 GitHub 定时备份。打开 NotesManager.exe 可以暂停或恢复计划、调整间隔、立即备份，以及查看最近一次任务结果。关闭窗口后由 Windows 任务计划程序继续运行。

## 在已配置的电脑上使用

- 双击 NotesManager.exe，或运行 build.cmd 从源码重新编译。程序使用 C#、WPF 和 .NET Framework 4.x，编译脚本使用 64 位 Windows 的 csc.exe。
- 开关立即生效。间隔可输入 1 至 1440 的整数分钟，点击「保存间隔」后从当前时间重新计时。
- 自动备份开启且任务空闲时可点击「立即备份」。最近日志只显示最后一次结果。
- 桌面程序只管理名为 Obsidian-LearningNotes-Upload 的现有任务。单独复制 EXE 到其他电脑不会自动安装备份任务。

## 文件

| 文件 | 用途 |
| --- | --- |
| Manager.cs | 读取和修改计划任务、展示状态、打开本地目录和 GitHub |
| Main.xaml | WPF 界面，编译时嵌入程序 |
| build.cmd | 在当前目录生成 NotesManager.exe |
| NotesManager.exe | 桌面版可执行文件 |
| UploadNotes.ps1 | 计划任务执行的备份脚本副本 |

## 在其他 Windows 电脑上恢复环境

1. 安装 Git for Windows，确保 git.exe 在用户 PATH 中。使用 Git Credential Manager 登录有权限的 GitHub 账号。不要将令牌写入脚本。
2. 将私有仓库 https://github.com/alanlucy891/learning-notes.git 克隆到当前用户的文档目录下的 learning-notes，使用 main 分支。为该仓库配置 Git 提交用户名和邮箱，确认 origin 的获取和推送地址均为上述 HTTPS 地址。在 Obsidian 中打开该文件夹。
3. 将 UploadNotes.ps1 放入 %LOCALAPPDATA%\LearningNotesSync。若 Git 不在 PATH 中，将 git.exe 的完整路径写入同目录的 git-path.txt。先审阅脚本，并确认本机策略允许运行。
4. 在 Windows 任务计划程序根目录创建 Obsidian-LearningNotes-Upload，选择当前用户登录时运行，使用普通权限。只设一个一次性时间触发器，每 15 分钟重复，持续时间为无限期。设置任务运行时不启动新实例。
5. 操作选择启动 powershell.exe，使用下方参数，把占位符替换为脚本实际绝对路径。手动运行任务后检查同目录 status.txt 和 GitHub 提交记录。

~~~text
-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "<UploadNotes.ps1 的绝对路径>"
~~~

## 备份范围与冲突

脚本自动提交新增或修改的 Markdown 笔记，跳过隐藏目录、附件和本地删除操作。仓库有未完成的 Git 操作、暂存内容或分支分叉时可能暂停并记录错误。远端只有可安全快进的 Markdown 更新时，脚本也会拉取到本地。请勿在笔记仓库中手动提交不希望上传的内容，已有本地提交可能随推送上传。

本项目只包含工具和脚本。学习笔记保存在独立的私有仓库中。
