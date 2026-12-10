# Publishing

GitHub repository: https://github.com/brianperezjct33/RealWalking-CS2

1. Upload the **complete source tree**, including `FPCSource/`, `UPSTREAM/`, `LICENSE`, scripts and localization.
2. Confirm the source commit corresponds to the Windows-built and game-tested DLL; record the DLL SHA-256 in the GitHub Release.
3. Use the **existing** Paradox Mods listing **165310** and its new-version publishing profile. Do not create a second listing.
4. Copy the descriptions from [English](PARADOX_MODS_EN.md) or [Chinese](PARADOX_MODS_ZH.md), attach the cover, and verify that the standalone package does not depend on a separate FPC installation.
5. Check the listing, then change its visibility from **Unlisted** to **Public** when ready.

## 发布 0.10.14（Windows）

当前待发布版本为 **0.10.14**，现有条目为 **165310**。发布前先确认线上还没有使用该版本号；若已使用，需要统一递增项目、发布配置及脚本中的版本号。

1. 关闭游戏，运行根目录 `Build.cmd`，输入 `BUILD`。它会备份旧的本地模组、编译并部署；不会上传。使用更新后的游戏和官方工具链重新编译。
2. 启动游戏验证这次编译的版本：公园道路行走、高度与边界、第一人称暂停/恢复、镜头流畅性及公交上下车。避免同时启用本地副本和订阅副本。具体回归步骤见 [0.10.14 发布记录](RELEASE_0.10.14.md)。维护者已确认 1.7.0f1 公园道路可正常行走，其余验收项仍需完成。
3. 关闭游戏，在项目根目录打开 PowerShell，运行 `./PUBLISH_EXISTING_165310.ps1`。这是预检，检查本地包、Harmony 及构建记录的 DLL 哈希，不会上传。
4. 确认无误后运行 `./PUBLISH_EXISTING_165310.ps1 -Upload`，按提示输入 `UPLOAD 165310`，上传到原条目。若发布器路径缺失，先配置官方工具链的 `CSII_MODPUBLISHERPATH`。
5. 在 Paradox Mods 核对版本 **0.10.14**、游戏兼容版本 **1.7.***、更新说明和可见性。同步对应源码到 GitHub，并在 Release 中记录实际发布 DLL 的 SHA-256。不要提交本地备份、游戏 DLL 或私有配置。

本次公园支持的中文更新说明：

> 兼容性：支持 Park Adventures 更新新增公园道路的第一人称行走，已在 Cities: Skylines II 1.7.0f1 中实测通过。

英文说明已同步至 [ReleaseNotes](../Properties/ReleaseNotes.md) 和发布配置的 ChangeLog。官方 [1.7.0f1 更新说明](https://store.steampowered.com/news/app/949230/view/704412002724873322) 将新增公园道路列在免费更新中，因此这里使用“Park Adventures 更新新增道路”的表述。
