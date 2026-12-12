# PlateUp-AppliancePicker

An improved version of **Dory's Appliance Picker** for PlateUp!: a cleaner F6 spawner window with sensible categories, hover details, prices, wallpapers and floors, multiplayer support for every player, localisation and input blocking.

**Dory's Appliance Picker** 的改进版：更清晰的 F6 家具生成窗口（合理分类、悬停详情、价格、墙纸和地板）、所有玩家都能用的联机支持、多语言、输入拦截。

| | |
|---|---|
| Original mod / 原作 | Dory's Appliance Picker |
| Original author / 原作者 | Abu Dory ([Steam](https://steamcommunity.com/profiles/76561198384097197)) |
| Workshop | https://steamcommunity.com/sharedfiles/filedetails/?id=3790911780 |
| Dependencies / 依赖 | Harmony, KitchenLib, PreferenceSystem (same as the original / 与原作相同) |

## Changes compared to the original / 相比原作的更新

| Area / 方面 | Original / 原作 | This version / 本版本 |
|---|---|---|
| F6 window / F6 窗口 | Small IMGUI list of names / 很小的 IMGUI 名称列表 | Unity UI window. Header: Free / Original-price toggle, search, close. Sidebar: All, Favourites, Starting loadout, categories. Grid: blueprint cards with picture and name<br>Unity UI 窗口。顶栏：免费/原价切换、搜索框、关闭；侧栏：全部、收藏、开局配置、各分类；网格：带图片和名称的蓝图卡片 |
| Names / 名称 | Internal asset names (e.g. `Belt`) / 内部资源名（如 `Belt`） | In-game localised names (e.g. Conveyor / 输送器). Where the game gives several items the same name (e.g. six 「托盘架」, two "Neon Sign", Strawberry crate called 「玉米」 like Corn), the English or asset name is added in brackets, on cards, hover cards and in the pause menu<br>游戏内的本地化名称（如 Conveyor / 输送器）。游戏里同名的物品（如 6 个「托盘架」、2 个 Neon Sign、草莓箱也叫「玉米」）会在括号里加上英文名或资源名，卡片、悬停卡和暂停菜单都一样 |
| Search / 搜索 | Internal name only / 仅内部名 | Localised, Chinese, English and asset names; while searching only "All" is active<br>本地化名、中文名、英文名、内部名都能搜到；搜索时只有「全部」可用 |
| Language / 语言 | English | Follows the game's interface language automatically (English, 简体/繁體中文) / 自动跟随游戏界面语言 |
| Input / 输入 | Clicks and typing also reached the game / 点击和打字会传到游戏里 | Game input is blocked while the window is open, including the closing click/key / 窗口打开时游戏收不到输入，关闭时的那次点击/按键也会被拦截 |
| Favourites / 收藏 | Lost on restart / 重启后丢失 | Saved across sessions / 重启后保留 |
| Pause menu / 暂停菜单 | English | Localised and follows language changes right away; uses the same categories as the F6 window (incl. wallpapers and floors); translated names in the A–Z view also show the asset name<br>已本地化，切换游戏语言后立即跟随；分类与 F6 窗口相同（含墙纸和地板）；A–Z 视图中译名后附带资源名 |
| Categories / 分类 | Shop tags (Cooking, Plumbing, …) plus a catch-all "Other" / 商店标签（烹饪、清洗……）外加一个「其他」 | All · Favourites · Starting loadout · Ingredients · Kitchen · Automation · Dining · Research · one entry per decoration series (Exclusive, Affordable, Charming, Formal, Refined …) · Other decorations · Beautify. No "Other" any more<br>全部 · 收藏 · 开局配置 · 食材 · 厨房 · 自动化 · 餐厅 · 研究 · 每个装饰系列一项（独家美味、实惠、魅力、庄重、雅致……）· 其他装饰 · 美化。不再有「其他」 |
| Item list / 物品列表 | Every appliance, incl. unfinished, dev-only and broken objects / 所有家具，包括未完成、开发用和异常物品 | Only appliances that are in the game's **blueprint pool** (can turn up as a blueprint in a normal run, see below). Also hidden: items without a name, scenery, plants, test/duplicate objects, and purely cosmetic decorations with no effect (e.g. seasonal event decorations)<br>只显示游戏**蓝图池**中的家具（正常游戏里能以蓝图出现的，见下文）。另外隐藏：没有名称的、场景物件、植物、测试/重复物件，以及没有任何效果的纯装饰品（例如节日活动装饰） |
| Not in the blueprint pool / 不在蓝图池 | — | Hidden, e.g. Piano, Rug, Lantern, Beer Tap, Upgrade Kit, Infinite Bin, Oven - Weak, Enchanting Desk, out-of-season event items, crates that only arrive as a parcel (Patties, Chocolate), and items only granted by cards that no run hands out (e.g. non-unlockable cards outside any card pack)<br>隐藏，例如钢琴、地毯、灯笼、啤酒龙头、升级套件、无限垃圾桶、弱化烤箱、附魔台、非当季活动物品，只会以包裹形式送达的食材箱（肉饼、巧克力），以及只由不会在游戏中发出的卡牌赠送的物品（例如不在任何卡包里的不可解锁卡） |
| Wallpapers & floors / 墙纸和地板 | Not available / 不支持 | "Beautify" spawns wallpaper and floor rolls (always free, like in the shop) / 「美化」可生成墙纸和地板（与商店一样始终免费） |
| Starting loadout / 开局配置 | — | Every card has "+ Add to start" (+1 per click, the same blueprint can be added several times; a ×N badge shows the count). The "Starting loadout" category lists them with − count + × and a clear-all button (needs a second click). When a **new** run is created (in the restaurant's first frame, right after the game's starting items, so they are part of the first night's autosave and survive "restart day" / continuing from HQ; not when loading a save, not in HQ) the host places that many **free** blueprint letters (price 0), one per tile: first on the post tiles in front of the restaurant (the door lane and the Booking Desk letter's tile stay free), then on free floor inside; wallpapers/floors arrive as rolls. Entries whose blueprint is not in the current list (blueprint pool / season / mod removed) stay saved but are not counted or handed out; the status line shows how many, clear-all removes them. Saved in the host's settings (at most 20 of one blueprint, 100 in total). In multiplayer the host's loadout counts: every player sees it and can change it without anyone's approval<br>每张卡片都有「+ 添至开局」（每点一次 +1，同一蓝图可加多张，卡片上的 ×N 显示数量）。「开局配置」分类中可用 − 数量 + × 调整，并可一键清空（需再点一次确认）。**新开局**时（餐厅第一帧、紧接游戏的开局物品之后，因此会写入第一夜的自动存档，「重新开始这一天」或从总部继续都不会丢；读档和总部不会触发），主机放置相应数量的**免费**蓝图信件（价格 0），每格一件：先放餐厅门前的投递格（门前通道和预订台信封的位置保持空出），放满后放到餐厅内的空地；墙纸/地板以卷的形式送达。不在当前蓝图列表中的条目（蓝图池/季节变化或 mod 已移除）仍会保存，但不计数也不发放；状态栏会显示数量，「清空」可删除。保存在主机设置中（单种最多 20 张，总计最多 100 张）。联机时以主机的配置为准：所有玩家都能看到并修改，无需他人同意 |
| Price / 价格 | Only a setting / 只有一个设置项 | In original-price mode every card shows the blueprint's price; cards, hover card and status line use the same format (`$20`) / 原价模式下每张卡片显示蓝图价格；卡片、悬停卡和状态栏格式一致（`$20`） |
| Details / 详情 | None / 无 | Hovering a card shows what it does, like the game's own info card: name, description, decoration points, tags, effect sections with range, upgradable / enchantable, price<br>鼠标悬停显示与游戏信息卡相同的内容：名称、描述、装饰值、标签、带范围的效果说明、可升级/可附魔、价格 |
| Multiplayer / 联机 | Only the host could spawn; on other players nothing happened / 只有主机能生成，其他玩家无效 | Every player can open F6 and spawn (and use the trash zone) without anyone's approval: other players' requests are sent to the host, which spawns at the requesting player. Everyone needs the same version of this mod<br>每个玩家都能打开 F6 生成（以及使用删除区域），无需他人同意：其他玩家的请求发给主机，由主机在该玩家位置生成。所有玩家需安装相同版本 |
| Mouse wheel / 鼠标滚轮 | Reached the game / 会传到游戏 | While the window is open the wheel only scrolls the picker. Other mods can check `AppliancePicker.ApplianceGUI.IsOpen`<br>窗口打开时滚轮只滚动选择器；其他 mod 可检查 `AppliancePicker.ApplianceGUI.IsOpen` |
| Language change / 切换语言 | — | The window rebuilds itself and the pause-menu texts are re-translated when the game language changes / 游戏语言改变时窗口自动重建，暂停菜单文字也随之更新 |
| Performance / 性能 | — | The item catalog is built once per game-data load (not on every F6); no per-frame allocations from the status line or the local-player lookup / 物品目录只在游戏数据加载时构建一次（不是每次按 F6）；状态栏和本地玩家读取不再每帧分配内存 |

## Blueprint pool / 蓝图池

Same sources as the game itself (decompiled, PlateUp 2026-12-12) / 与游戏本身的来源一致（反编译确认）：

| Source / 来源 | Game code / 游戏代码 | In pool / 入池 |
|---|---|---|
| Shop, blueprint desk, extra/starting blueprints / 商店、蓝图台、额外/开局蓝图 | `CreateShopOptions`: `IsPurchasable \|\| IsPurchasableAsUpgrade`, season Normal or the current one (by date) / 季节为普通或当前季节（按日期） | Yes / 是 |
| Research desk, enchanting desk / 研究台、附魔台 | `ImproveBlueprintAfterDuration`: blueprint becomes `Upgrades.Random()` / `Enchantments.Random()` | Upgrades and enchantments of pool items / 池内物品的升级和附魔结果 |
| Granted blueprints / 赠送蓝图 | `StartBonusEffect` (cards, appliances, garden plants), `CGrantsExtraBlueprint`, Booking Desk envelope, Christmas conveyor/buffet / 卡牌、家具、花园植物、预订台信封、圣诞传送带/自助餐 | Yes / 是 |
| Cards that grant blueprints / 赠送蓝图的卡牌 | Only cards a run can hand out: cards of the default unlock pack, of each restaurant setting's pack and of packs added by `AddCardPackEffect` (after the pack's fixed filters, e.g. `FilterBasic`: `IsUnlockable`), their sub-option cards, the setting's starting card and heat cards / 只算一局里真正会发出的卡：默认卡包、各餐厅设定的卡包、`AddCardPackEffect` 加入的卡包中的卡（经卡包固定过滤，如 `FilterBasic` 的 `IsUnlockable`），以及它们的子选项卡、设定的开局卡和热度卡 | Yes / 是 |
| Staples / 必备品 | `ShopEffect.AddStaple` only tags an existing shop option / 只标记已有商店选项 | No extra items / 不额外加入 |
| Parcels / 包裹 | Dish start providers (`Item.DedicatedProvider`), weak variants, starting items, table/sink top-ups / 菜品开局食材箱、弱化版、开局物品、补发桌子/水槽 | No (not blueprints) / 否（不是蓝图） |
| Wallpapers & floors / 墙纸和地板 | Decor shop: `Decor.IsAvailable` | Yes / 是 |

## Build / 编译

```sh
dotnet build src/AppliancePicker.csproj -c Release
```

`lib/` holds reference-only assemblies (signatures, no code), so it builds anywhere, including CI.
Every push to `main` builds the DLL and publishes it as a GitHub Release (`build-N`); pushing a `v*` tag publishes a release with that name.

`lib/` 中是只含 API 签名、不含代码的引用程序集，所以任何环境（包括 CI）都能编译。每次推送到 `main` 都会自动编译，并以 `build-N` 发布到 Releases；推送 `v*` 标签则以该标签名发布。

## Multiplayer / 联机

| | |
|---|---|
| How / 原理 | The host keeps one hidden channel entity whose view exists on every player's machine. A player's view sends a request (in a vanilla `NameplateView.ResponseData` string, routed by its own `HandleType`) to `PickerRequestHandler` on the host, which spawns at that player and answers with a vanilla `AchievementDistributionView.ViewData`. No custom network types, so nothing else has to be patched.<br>主机保留一个隐藏的通道实体，每个玩家都有它的 view。玩家通过 view 发送请求（装在原版 `NameplateView.ResponseData` 字符串里，用自有 `HandleType` 路由）给主机的 `PickerRequestHandler`，主机在该玩家位置生成，并用原版 `AchievementDistributionView.ViewData` 回复。没有自定义网络类型，无需额外补丁。 |
| Host / single player / 主机/单人 | Spawns directly, exactly as before / 与以前完全相同，直接生成 |
| Requirement / 要求 | Everyone runs the same version of this mod / 所有玩家安装相同版本 |

## Tests / 测试

```sh
dotnet run --project tests/OfflineTests -- path/to/appliances-dump.json
```

Offline checks of the catalog rules (incl. the blueprint pool; `--season=Christmas` / `--season=Halloween` simulate the event seasons), the hover text and the channel format against a dump of the game data.
In-game self-test: start the game with `--apcn-selftest` (optional `--apcn-selftest-wait=SECONDS`, `--apcn-selftest-quit`, `--apcn-selftest-startrun` = leave the title screen and start a random new restaurant from the HQ for the spawn checks; this writes an autosave).
It writes `result.txt` and screenshots to `D:/Proj/PlateUp/_test/AppliancePicker/`; without the argument it does nothing.

离线测试用游戏数据导出文件检查分类规则、悬停文本和通道格式。游戏内自检：启动参数加 `--apcn-selftest`，结果与截图写入 `D:/Proj/PlateUp/_test/AppliancePicker/`；可选 `--apcn-selftest-startrun`：自动离开标题画面并从总部开一局随机新餐厅来测试生成（会写入自动存档）；不加参数时完全不运行。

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
