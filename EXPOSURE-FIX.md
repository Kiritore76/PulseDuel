# 武器 HDR 泛光白屏修复

已在独立副本复现截图中的症状：保留 HDR、Bloom、ACES 时，狙击枪所在右下区域约 38.33% 像素变成近纯白。仅限制能量材质或关闭金属环境反射均未消除问题；为 Bloom 输入设置亮度上限后恢复。此前模型展示检查未充分覆盖 HDR 后处理链路，此次增加该回归检查。

修复：
- WeaponExposureGuard 在运行时添加高优先级 Bloom 覆盖，clamp=2、intensity=0.16、threshold=1.1，保留 HDR、ACES 和能量效果，不修改场景材质或资产的后期配置。
- WeaponEnergyFlow 为颜色、能量、脉冲、时钟和法线添加安全范围与零向量保护，输出上限 1.5。
- 枪口特效降低峰值且保证 alpha=1；冲击环在激活之前设置初始尺寸，避免激活首帧出现默认大圆环。

验证：Runtime/Editor C# 编译通过。独立副本 DX11 使用 ARGBHalf 浮点 HDR 目标，并确认摄像机后处理开启，对五种武器分别检查静止与开火后画面，均通过。最终手枪区域近纯白覆盖率约0.033%/0.032%；该指标是回归检查，不是画质或性能分数。完整记录见 .codex-checks/exposure/result.txt。
DX12 验证实例在 Mono 程序集加载阶段原生崩溃，未完成 DX12 运行验证。未改动用户图形 API 或关闭用户编辑器。旧图与日志保留在 .codex-checks/exposure-before/；修复后截图位于 .codex-checks/exposure/。

应用：停止旧 Play，等待 Unity 编译完成，再重新点击 Play。仅重新开始回合不会重新执行 RoundManager.Start，因此必须退出并重新进入 Play。
