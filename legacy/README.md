# Windows 稳定版发布

在 Windows x64 使用 Node.js 24、.NET Framework 4.8，执行 npm ci 和 ./build.ps1。运行 build/stable/CatCursor.exe 检查效果。源码位于 src，构建产物写入 build，不提交运行库、个人设置或可执行文件。

发布前在干净的 main 提交上运行 npm test，确认第三方许可与发布范围。推送新的 vX.Y.Z 标签时，release.yml 在独立环境重新构建并验证解压后的动画引擎，将 ZIP 和 SHA256SUMS.txt 发布到 GitHub Releases。不要覆盖已发布标签。

v1.0.0 归档了原有稳定版和实验包。实验包下载链接使用固定版本，避免新稳定版发布后失效。移动端和 macOS 的开发构建继续由各平台工作流生成，实机验收后再作为发布附件。
