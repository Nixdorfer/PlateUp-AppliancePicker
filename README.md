# PlateUp-AppliancePicker

An improved version of **Dory's Appliance Picker** for PlateUp!: a cleaner F6 spawner window, localisation, and input blocking.

**Dory's Appliance Picker** 的改进版：更清晰的 F6 家具生成窗口、多语言支持、输入拦截。

| | |
|---|---|
| Original mod / 原作 | Dory's Appliance Picker |
| Original author / 原作者 | Abu Dory ([Steam](https://steamcommunity.com/profiles/76561198384097197)) |
| Workshop | https://steamcommunity.com/sharedfiles/filedetails/?id=3790911780 |
| Dependencies / 依赖 | Harmony, KitchenLib, PreferenceSystem (same as the original / 与原作相同) |

## Changes compared to the original / 相比原作的更新

| Area / 方面 | Original / 原作 | This version / 本版本 |
|---|---|---|
| F6 window / F6 窗口 | Small IMGUI list of names / 很小的 IMGUI 名称列表 | Unity UI window. Header: Free / Original-price toggle, search, close. Sidebar: All, Favourites, categories. Grid: blueprint cards with picture and name<br>Unity UI 窗口。顶栏：免费/原价切换、搜索框、关闭；侧栏：全部、收藏、各分类；网格：带图片和名称的蓝图卡片 |
| Names / 名称 | Internal asset names (e.g. `Belt`) / 内部资源名（如 `Belt`） | In-game localised names (e.g. Conveyor / 输送器) / 游戏内的本地化名称（如 Conveyor / 输送器） |
| Search / 搜索 | Internal name only / 仅内部名 | Localised, Chinese, English and asset names; while searching only "All" is active<br>本地化名、中文名、英文名、内部名都能搜到；搜索时只有「全部」可用 |
| Language / 语言 | English | Follows the game's interface language automatically (English, 简体/繁體中文) / 自动跟随游戏界面语言 |
| Input / 输入 | Clicks and typing also reached the game / 点击和打字会传到游戏里 | Game input is blocked while the window is open, including the closing click/key / 窗口打开时游戏收不到输入，关闭时的那次点击/按键也会被拦截 |
| Favourites / 收藏 | Lost on restart / 重启后丢失 | Saved across sessions / 重启后保留 |
| Pause menu / 暂停菜单 | English | Localised; translated names in the A–Z view also show the asset name / 已本地化；A–Z 视图中译名后附带资源名 |

## Build / 编译

```sh
dotnet build src/AppliancePicker.csproj -c Release
```

`lib/` holds reference-only assemblies (signatures, no code), so it builds anywhere, including CI.
Every push to `main` builds the DLL and publishes it as a GitHub Release (`build-N`); pushing a `v*` tag publishes a release with that name.

`lib/` 中是只含 API 签名、不含代码的引用程序集，所以任何环境（包括 CI）都能编译。每次推送到 `main` 都会自动编译，并以 `build-N` 发布到 Releases；推送 `v*` 标签则以该标签名发布。

## Install / 安装

Download `AppliancePicker.dll` from [Releases](../../releases) and replace the DLL in the mod's Workshop folder
(`steamapps/workshop/content/1599600/3790911780/`), or put it in `PlateUp/Mods/AppliancePicker/`
and unsubscribe from the Workshop version. Steam may restore the Workshop DLL when that mod updates.

从 [Releases](../../releases) 下载 `AppliancePicker.dll`，替换该 mod 在 Workshop 目录（`steamapps/workshop/content/1599600/3790911780/`）中的 DLL；
或放进 `PlateUp/Mods/AppliancePicker/`，并取消订阅 Workshop 版。Workshop 版更新时，Steam 可能会把 DLL 还原。

## Credits & disclaimer / 署名与声明

This is an unofficial modification. The original mod and all rights to its code belong to its author(s) listed above.
The baseline commit is a decompile of the Workshop DLL, because no source was published; it is kept so the changes are reviewable.
If you are the original author and want this taken down or merged upstream, please open an issue.

本仓库为非官方修改版。原 mod 及其代码的一切权利归上文所列原作者所有。基线提交是 Workshop DLL 的反编译结果（原作未公开源码），保留它是为了方便查看改动。
原作者如希望下架或合并到原版，请提交 issue。
