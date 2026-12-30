# 待办事项

## macOS

- [ ] 修复点击其他应用后系统光标重新出现的问题。

  在 Appearance → Cursor 选择 Black Dot、Cat Paw 或 Hidden，再点击其他应用窗口。Cat Cursor 失去焦点后，系统箭头可能重新出现，与自定义光标同时显示，或使 Hidden 失效。

  优先调查公开 API。曾验证通过非公开的 SetsCursorInBackground 属性并在失焦后重新隐藏指针可以缓解问题，因系统兼容性风险已撤回。

  验收时检查点击、跨应用切换、全屏及多屏场景下系统指针的实际可见性和点击穿透。切回 System 或退出后，系统指针应正常恢复。
