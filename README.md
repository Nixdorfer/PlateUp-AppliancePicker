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
| Names / 名称 | Internal asset names (e.g. `Belt`) / 内部资源名（如 `Belt`） | In-game localised names (e.g. Conveyor / 输送器). Where the game gives several items the same name (e.g. six 「托盘架」, two "Neon Sign", Strawberry crate called 「玉米」 like Corn), a qualifier in the same language is added in brackets, on cards, hover cards and in the pause menu: what it is for (「托盘架 (曲奇)」, 「玉米 (草莓)」), the decoration series (「吊灯 (实惠)」 / "Ceiling Light (Formal)"), or the series plus a number (「画作 (雅致 2)」); English / asset names only in the English UI, so a Chinese UI never mixes in English<br>游戏内的本地化名称（如 Conveyor / 输送器）。游戏里同名的物品（如 6 个「托盘架」、2 个 Neon Sign、草莓箱也叫「玉米」）会在括号里加上同一语言的区分说明，卡片、悬停卡和暂停菜单都一样：用途（「托盘架 (曲奇)」「玉米 (草莓)」）、装饰系列（「吊灯 (实惠)」）或系列加编号（「画作 (雅致 2)」）；英文名/资源名只在英文界面使用，中文界面不会夹杂英文 |
| Search / 搜索 | Internal name only / 仅内部名 | Localised, Chinese, English and asset names; while searching only "All" is active<br>本地化名、中文名、英文名、内部名都能搜到；搜索时只有「全部」可用 |
| Language / 语言 | English | Follows the game's interface language automatically (English, 简体/繁體中文) / 自动跟随游戏界面语言 |
| Input / 输入 | Clicks and typing also reached the game / 点击和打字会传到游戏里 | Game input is blocked while the window is open, including the closing click/key / 窗口打开时游戏收不到输入，关闭时的那次点击/按键也会被拦截 |
| Favourites / 收藏 | Lost on restart / 重启后丢失 | Saved across sessions / 重启后保留 |
| Pause menu / 暂停菜单 | English | Localised and follows language changes right away; uses the same categories as the F6 window (incl. wallpapers and floors); translated names in the A–Z view also show the asset name<br>已本地化，切换游戏语言后立即跟随；分类与 F6 窗口相同（含墙纸和地板）；A–Z 视图中译名后附带资源名 |
| Categories / 分类 | Shop tags (Cooking, Plumbing, …) plus a catch-all "Other" / 商店标签（烹饪、清洗……）外加一个「其他」 | All · Favourites · Starting loadout · Ingredients · Kitchen · Automation · Dining · Research · one entry per decoration series (Exclusive, Affordable, Charming, Formal, Refined …) · Other decorations · Beautify. No "Other" any more<br>全部 · 收藏 · 开局配置 · 食材 · 厨房 · 自动化 · 餐厅 · 研究 · 每个装饰系列一项（独家美味、实惠、魅力、庄重、雅致……）· 其他装饰 · 美化。不再有「其他」 |
| Item list / 物品列表 | Every appliance, incl. unfinished, dev-only and broken objects / 所有家具，包括未完成、开发用和异常物品 | Only appliances that are in the game's **blueprint pool** (can turn up as a blueprint in a normal run, see below). Also hidden: items without a name, scenery, plants, test/duplicate objects, and purely cosmetic decorations with no effect (e.g. seasonal event decorations)<br>只显示游戏**蓝图池**中的家具（正常游戏里能以蓝图出现的，见下文）。另外隐藏：没有名称的、场景物件、植物、测试/重复物件，以及没有任何效果的纯装饰品（例如节日活动装饰） |
| Not in the blueprint pool / 不在蓝图池 | — | Hidden, e.g. Piano, Rug, Lantern, Beer Tap, Upgrade Kit, Infinite Bin, Oven - Weak, Enchanting Desk, out-of-season event items, crates that only arrive as a parcel (Patties, Chocolate), and items only granted by cards that no run hands out (e.g. non-unlockable cards outside any card pack)<br>隐藏，例如钢琴、地毯、灯笼、啤酒龙头、升级套件、无限垃圾桶、弱化烤箱、附魔台、非当季活动物品，只会以包裹形式送达的食材箱（肉饼、巧克力），以及只由不会在游戏中发出的卡牌赠送的物品（例如不在任何卡包里的不可解锁卡） |
| Wallpapers & floors / 墙纸和地板 | Not available / 不支持 | "Beautify" spawns wallpaper and floor rolls (always free, like in the shop) / 「美化」可生成墙纸和地板（与商店一样始终免费） |
| Starting loadout / 开局配置 | — | Every card has "+ Add to start" (+1 per click, the same blueprint can be added several times; a ×N badge shows the count). The "Starting loadout" category lists them with − count + × and a clear-all button (needs a second click). When a **new** run is created (in the restaurant's first frame, right after the game's starting items, so they are part of the first night's autosave and survive "restart day" / continuing from HQ; not when loading a save, not in HQ) the host hands that many copies out for **free** (see "Starting loadout modes" below: placed in the restaurant as ready furniture, or with **Blueprint mode** as free blueprint letters, price 0, one per tile at the door like any other spawn) (see "Spawn position"; the Booking Desk letter's tile stays free) with one toast per blueprint (×N); wallpapers/floors arrive as rolls. Entries whose blueprint is not in the current list (blueprint pool / season / mod removed) stay saved but are not counted or handed out; the status line shows how many, clear-all removes them. Saved in the host's settings (at most 20 of one blueprint, 100 in total). In multiplayer the host's loadout counts: every player sees it and can change it without anyone's approval<br>每张卡片都有「+ 添至开局」（每点一次 +1，同一蓝图可加多张，卡片上的 ×N 显示数量）。「开局配置」分类中可用 − 数量 + × 调整，并可一键清空（需再点一次确认）。**新开局**时（餐厅第一帧、紧接游戏的开局物品之后，因此会写入第一夜的自动存档，「重新开始这一天」或从总部继续都不会丢；读档和总部不会触发），主机**免费**发放相应数量（见下文「开局配置模式」：直接作为家具摆放在餐厅内，或开启**蓝图模式**后作为免费蓝图信件（价格 0）送到门口，每格一件，位置规则与普通生成相同）（见「生成位置」；预订台信封的位置保持空出），每种蓝图一条通知（×N）；墙纸/地板以卷的形式送达。不在当前蓝图列表中的条目（蓝图池/季节变化或 mod 已移除）仍会保存，但不计数也不发放；状态栏会显示数量，「清空」可删除。保存在主机设置中（单种最多 20 张，总计最多 100 张）。联机时以主机的配置为准：所有玩家都能看到并修改，无需他人同意 |
| Spawn position / 生成位置 | At the player's feet, every spawn stacked on the same spot / 生成在玩家脚下，多次生成叠在同一位置 | Like the game's own deliveries: on the post tiles in front of the restaurant, nearest to the front door first (door lane, reroll / practice / nameplate tiles stay free; with the game's "letters inside" option: inside like the game). One item per tile, never on a tile with furniture, a letter, a parcel or a roll, never twice on the same tile (also for several spawns in one frame or a batch). When the door area is full: free floor inside, nearest to the door first, not next to a door / hatch or a table, only where players can reach it, never where it would wall off the door, a corridor or a room, and never on the last free side of an appliance or a chair. Only if all of that is full: the nearest free outdoor tile beyond the post rows, within the area the game itself delivers to (the toast says so); with letters outside this area is just the post rows, so that step rarely has room. If no tile at all is free: the game's own fallback tile in front of the door (items then share it). Wallpapers / floors also go to the door (the game puts shop rolls inside). In the HQ (no restaurant door): the nearest free tile the player can walk to (never behind a wall or outside the building)<br>与游戏自身的投递一致：放在餐厅门前的投递格，离大门最近的优先（门前通道、重抽/练习/店名牌格保持空出；开启游戏的「信件在室内生成」时与游戏一样放室内）。每格一件，绝不放在已有家具、信件、包裹或墙纸/地板卷的格子上，也不会重叠（同一帧多次生成或批量生成也一样）。门口放满后：放到室内空地，离大门近的优先，不贴着门/窗口或桌子，只放玩家走得到的位置，绝不堵住大门、过道或房间，也不占用家具或椅子仅剩的可用一侧。若室内也满了：放到投递格外最近的室外空地，且不超出游戏自身的投递范围（通知中会说明）；信件在室外生成时这个范围基本就是投递格，所以这一步很少有空位。若完全没有空格：放在游戏自己的备用格（门前，物品会叠在一起）。墙纸/地板卷同样放在门口（游戏商店的卷会放室内）。总部（没有餐厅大门）：放在玩家走得到的最近空格（不会隔墙或落到总部外） |
| Spawn notice / 生成通知 | — | Every spawn shows a toast in the top-right corner, e.g. "Blueprint spawned: Hob (at the door)" / 「已生成蓝图：灶台（门口）」, "(inside, the door area is full)" / 「（室内空地，门口已满）」. It appears at once at full opacity, stays 3 s in total and fades out at the end; several toasts stack under each other and scroll up as older ones go, never overlapping (at most 8 on screen; more wait their turn while the oldest fade out early, none is skipped; a loading stutter does not use up a toast's 3 s). A batch or the starting loadout shows one toast per blueprint and place with ×N. Unscaled time (works while paused and in the HQ), never takes input or blocks a click. In multiplayer the host broadcasts every spawn, so every player sees the toast in their own language (in the HQ: "next to you" for the player who asked, "next to [player name]" for the others; starting-loadout toasts show for everyone at the same time)<br>每次生成都会在右上角弹出通知，如「已生成蓝图：灶台（门口）」「（室内空地，门口已满）」。立即以完全不透明出现，总共停留 3 秒，最后渐隐；多条通知上下排列，旧的消失后其余向上滚动，互不重叠（屏幕上最多 8 条；更多的排队，最旧的提前渐隐让位，不会漏掉；加载卡顿不计入 3 秒）。批量生成和开局配置按蓝图与位置合并为一条，显示 ×N。使用不受暂停影响的时间（暂停时、总部里也有效），不拦截输入，不挡点击。联机时主机广播每次生成，所有玩家都能看到用各自语言显示的通知（总部：请求者看到「你身旁」，其他人看到「某某身旁」；开局配置的通知所有人同时显示） |
| Price / 价格 | Only a setting / 只有一个设置项 | In original-price mode every card shows the blueprint's price; cards, hover card and status line use the same format (`$20`) / 原价模式下每张卡片显示蓝图价格；卡片、悬停卡和状态栏格式一致（`$20`） |
| Details / 详情 | None / 无 | Hovering a card shows what it does, like the game's own info card: name, description, decoration points, tags, effect sections with range, upgradable / enchantable, price<br>鼠标悬停显示与游戏信息卡相同的内容：名称、描述、装饰值、标签、带范围的效果说明、可升级/可附魔、价格 |
| Multiplayer / 联机 | Only the host could spawn; on other players nothing happened / 只有主机能生成，其他玩家无效 | Every player can open F6 and spawn (and use the trash zone) without anyone's approval: other players' requests are sent to the host, which spawns at the front door (in the HQ: at the requesting player) and shows the toast to everyone. Everyone needs the same version of this mod<br>每个玩家都能打开 F6 生成（以及使用删除区域），无需他人同意：其他玩家的请求发给主机，由主机在门口生成（总部：在该玩家身边），并向所有人显示通知。所有玩家需安装相同版本 |
| Mouse wheel / 鼠标滚轮 | Reached the game / 会传到游戏 | While the window is open the wheel only scrolls the picker. Other mods can check `AppliancePicker.ApplianceGUI.IsOpen`<br>窗口打开时滚轮只滚动选择器；其他 mod 可检查 `AppliancePicker.ApplianceGUI.IsOpen` |
| Language change / 切换语言 | — | The window rebuilds itself and the pause-menu texts are re-translated when the game language changes / 游戏语言改变时窗口自动重建，暂停菜单文字也随之更新 |
| Performance / 性能 | — | The item catalog is built once per game-data load (not on every F6); no per-frame allocations from the status line or the local-player lookup / 物品目录只在游戏数据加载时构建一次（不是每次按 F6）；状态栏和本地玩家读取不再每帧分配内存 |

## Starting loadout modes / 开局配置模式

| | |
|---|---|
| Blueprint mode / 蓝图模式 | Every appliance card in "Starting loadout" has a **Blueprint mode: On / Off** switch (saved per entry, shared with every player like the rest of the loadout). **Off (default):** the copies are placed **in the restaurant as ready furniture** at the start of a new run (inside the building only, against a wall and in the kitchen first; tables on open floor in a dining room first with their chair sides kept free and away from other tables; never on the entrance, a door/hatch tile or next to a table, only where players can reach it, never cutting off the door, a corridor, a room or an appliance's last free side, nearest to the front door first; toast "Placed: X (in the restaurant)"). If the restaurant has no such tile left, that copy comes as a free blueprint letter at the door instead. **On:** the copies arrive as **free blueprint letters (price 0)** in front of the door (same tiles and rules as every other spawn). Wallpapers and floors always arrive as rolls at the door (no switch)<br>「开局配置」中每张家具卡片都有 **蓝图模式：开/关** 开关（按条目保存，与开局配置的其他内容一样所有玩家共享）。**关（默认）**：新开局时直接作为**已摆放好的家具放在餐厅内**（只放在建筑内，优先靠墙、优先厨房；桌子优先放在餐厅空地，四周留出椅子位置并与其他桌子保持距离；不放在入口格、门/窗口格或桌子旁边，只放玩家走得到的位置，不会堵住大门、过道、房间或家具仅剩的操作面，离大门近的优先；通知「已摆放：X（餐厅内）」）。餐厅内已没有合适空位时，该件改为门口的免费蓝图信件。**开**：以**免费蓝图信件（价格 0）**送到门口（与其他生成相同的格子和规则）。墙纸/地板始终以卷的形式送到门口（没有开关） |
| Original furniture / 原本家具 | Button **Original furniture: On / Off** in the top-right of the "Starting loadout" page (host setting, saved, shared; default On = vanilla). **Off:** a new run starts without the game's generic starting furniture. Done at creation time: the pieces are taken out of the layout (`CLayoutAppliancePlacement`) right before the game's `CreateNewKitchen` creates them, so nothing appears, flickers or is refunded. Loading a run, restarting the day and the HQ are not affected<br>「开局配置」页右上角的 **原本家具：开/关** 按钮（主机设置，会保存并共享；默认开 = 原版）。**关**：新开局不再生成游戏原本的通用家具。在创建时处理：在游戏的 `CreateNewKitchen` 创建家具之前就从布局（`CLayoutAppliancePlacement`）中移除，因此不会出现、闪烁或退款。读档、重新开始这一天和总部不受影响 |
| Removed when Off / 关闭时移除 | Generic furniture = every layout profile's table, counter (incl. hatch counters) and kitchen set (`RequiredAppliances`: sink, bin, cabinets …) and their weak variants<br>通用家具 = 所有布局的桌子、台面（含窗口台面）和厨房套装（`RequiredAppliances`：水槽、垃圾桶、柜子……）及其弱化版 |
| Kept when Off / 关闭时保留 | (1) Items brought from the HQ storage (parcels outside the door, `CreateStartingItems`): untouched. (2) What the starting dish needs: the kitchen's ingredient slots ("Item Source Reservation") stay, so the game's own `HandleNewDish` / `HandleNewIngredients` put the dish's cooking equipment and ingredient boxes on them in the kitchen exactly as in vanilla; a generic piece the dish needs, counted like `HandleNewDish`: the basic appliance of each required process (e.g. the hob for cooking, counters for chopping, as many as the process needs) stays where the game put it; ingredient providers and anything else the dish is missing are delivered by the game itself (`HandleNewDish`), so the dish can always be cooked. (3) Scenery and the restaurant setting's own fixtures (walls, street, nameplate, outdoor bin, conveyor of the conveyor setting, bakery ingredients …)<br>（1）从总部仓库带来的物品（门外的包裹，`CreateStartingItems`）：不受影响。（2）开局菜品所需的：厨房里的食材预留位（「Item Source Reservation」）保留，游戏自身的 `HandleNewDish` / `HandleNewIngredients` 会像原版一样把菜品所需的烹饪家具和食材箱放在这些位置上；若通用家具中有菜品需要的，按 `HandleNewDish` 的规则计算，每个必需工序的基础家具（如烹饪用的灶台、切菜用的台面，按工序需要的数量）保留在原位；食材箱及菜品缺少的其他东西由游戏自己发放（`HandleNewDish`），菜品一定能做。（3）场景和餐厅设定自带的固定物（墙、街道、店名牌、室外垃圾桶、传送带设定的传送带、面包房的食材……） |
| Safety net / 保底 | The game's own `GrantNecessaryAppliances` still runs every night: with no table at all it posts one table parcel, if the dish needs washing up and there is no sink it posts a sink, and plates if there are none, so a run without original furniture can always be played. Add your own tables / sink to the loadout to avoid them<br>游戏自身的 `GrantNecessaryAppliances` 每晚照常运行：完全没有桌子时会寄来一张桌子，菜品需要洗碗而没有水槽时寄来水槽，没有盘子时寄来盘子，所以关闭原本家具后也一定能正常游玩。想避免这些，可以在开局配置里加入自己的桌子/水槽 |
| Price / 价格 | Everything the starting loadout hands out is free: placed furniture costs nothing, blueprint letters have price 0<br>开局配置发放的一切都免费：摆放的家具不花钱，蓝图信件价格为 0 |
| Multiplayer / 联机 | Blueprint mode and Original furniture are part of the host's loadout: every player sees and changes them (`lo_bp` / `lo_orig` requests); a saved loadout read by an older version keeps its entries and only loses the two settings. A host with an older version refuses the two requests: the player's switch goes back to the host's state and the status line says the host's version lacks the setting (the rest of the loadout can still be edited)<br>蓝图模式和原本家具都属于主机的开局配置：所有玩家都能看到和修改（`lo_bp` / `lo_orig` 请求）；旧版本 mod 读取保存的配置时保留条目，只丢失这两项设置。主机使用旧版本时会拒绝这两项请求：玩家的开关恢复为主机的状态，状态栏提示主机版本没有这项设置（配置的其余部分仍可修改） |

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
| How / 原理 | The host keeps one hidden channel entity whose view exists on every player's machine. A player's view sends a request (in a vanilla `NameplateView.ResponseData` string, routed by its own `HandleType`) to `PickerRequestHandler` on the host, which spawns (at the front door) and answers with a vanilla `AchievementDistributionView.ViewData`; after every spawn it also broadcasts a spawn notice the same way, so every player shows the toast. No custom network types, so nothing else has to be patched.<br>主机保留一个隐藏的通道实体，每个玩家都有它的 view。玩家通过 view 发送请求（装在原版 `NameplateView.ResponseData` 字符串里，用自有 `HandleType` 路由）给主机的 `PickerRequestHandler`，主机生成（在门口）后用原版 `AchievementDistributionView.ViewData` 回复；每次生成后还以同样方式广播生成通知，让所有玩家显示通知。没有自定义网络类型，无需额外补丁。 |
| Host / single player / 主机/单人 | Spawns directly (no network round trip) / 直接生成（不经网络） |
| Requirement / 要求 | Everyone runs the same version of this mod / 所有玩家安装相同版本 |

## Tests / 测试

```sh
dotnet run --project tests/OfflineTests -- path/to/appliances-dump.json
```

Offline checks of the catalog rules (incl. the blueprint pool; `--season=Christmas` / `--season=Halloween` simulate the event seasons), the hover text and the channel format against a dump of the game data, plus the spawn placement (tile order, reservation, door → inside → outside, reachability, appliance access, delivery bounds, HQ walls), the toast timing, and the starting loadout modes (blueprint mode / original furniture in the saved text, what Original furniture Off removes and keeps, the room planner for placed furniture).
The in-game self-test spawns enough blueprints in one frame to fill the door area and overflow inside, checks that every one is on its own free tile, nearest to the door first, and that the game's own TileManager registers each tile as taken, then checks the toasts (top-right, full opacity at once, fading, gone after 3 s, not overlapping, no input) and saves `toast.png`; the test letters are removed again.
In-game self-test: start the game with `--apcn-selftest` (optional `--apcn-selftest-wait=SECONDS`, `--apcn-selftest-quit`, `--apcn-selftest-startrun` = leave the title screen and start a random new restaurant from the HQ for the spawn checks; this writes an autosave).
`--apcn-selftest-original=off` runs the new restaurant with Original furniture Off (default: On): checks that no generic piece is created, what the dish needs, the scenery and the HQ storage items are, that the dish can be cooked after the first night's setup, that blueprint-mode entries are free letters on the game's post tiles and the others ready furniture inside the building that players can reach.
It writes `result.txt` and screenshots to `D:/Proj/PlateUp/_test/AppliancePicker/`; without the argument it does nothing.

离线测试用游戏数据导出文件检查分类规则、悬停文本和通道格式，并检查生成位置（格子顺序、占用、门口 → 室内 → 室外、可达性、家具操作面、投递范围、总部墙体）和通知计时。游戏内自检会在同一帧生成足以填满门口并溢出到室内的蓝图，检查每件都在独立的空格、离门近的优先、游戏自身的 TileManager 也登记为已占用，再检查通知（右上角、立即不透明、渐隐、3 秒后消失、不重叠、不拦截输入）并保存 `toast.png`，测试信件随后删除。游戏内自检：启动参数加 `--apcn-selftest`，结果与截图写入 `D:/Proj/PlateUp/_test/AppliancePicker/`；可选 `--apcn-selftest-startrun`：自动离开标题画面并从总部开一局随机新餐厅来测试生成（会写入自动存档）；加 `--apcn-selftest-original=off` 时新餐厅关闭原本家具（默认开），检查不生成任何通用家具、菜品所需家具/场景/总部仓库物品仍在、第一夜准备后菜品可以制作、蓝图模式条目是门口投递格上的免费信件、其他条目是建筑内玩家可达的已摆放家具。不加参数时完全不运行。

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
