# 寵物原型（pet-prototype）導覽

> 給第一次看這個專案的人（或 AI）。最後更新：2026-12-22，分支 `design/cozy-lantern-world`。
> repo 裡還有另一個 Unity 專案 `unity/`（《牧羊人》Case01、戰鬥、異常街道），**跟這個原型無關**，目前暫停。

## 這是什麼

> 2026-12-16 設計稿 · [主角建模、毛球身分與建模重製計畫](../docs/design/CLAY_TRIO_AND_MOFU_V0_1.md)

一個獨立的 Unity 小專案，用來**先驗證玩法**，之後才套回《牧羊人》的世界觀。

- 主角是**三顆活的陶土球**（大、中、小），可以疊在一起走，也可以拆開分別操控。旁邊跟著一隻寵物「毛球」。
- 世界裡的「失序」都是**灰色、沒有顏色**。玩家的工作是把顏色和光帶回來。
- 畫面是固定的斜上方俯視鏡頭（從西南往東北看，不會轉），像在看一個小模型。

## 怎麼打開

1. 安裝 **Unity 2022.3.18f1**（URP 14）。
2. 用 Unity Hub 開啟 `pet-prototype/` 資料夾。
3. 開 `Assets/Scenes/PetPrototype.unity`，按 Play。**這是唯一的遊戲入口**：從工坊開始，走出東側隧道後進到最新的赤土高原。

新版《被遺棄的國度》的灰盒是另一個獨立場景：`Assets/Scenes/ToyFactoryGreybox.unity`，[試走說明](../docs/design/TOY_FACTORY_GREYBOX.md)。

想跳過工坊，直接看高原：在工坊裡按 F5。離開洞穴後會自動走到崖邊，按 Space 可略過全景。

三顆球集合時可按 F1 到壁畫谷、F2 到失色河跳石渡口、F3 到聚落、F4 到洞口。

[失色河灰盒試玩路線與操作](../docs/design/PLATEAU_AND_WORKSHOP_PLAYTEST.md)。

`Assets/RedEarthStudy/RedEarthStudy.unity` 和 `Assets/SewingStudy/SewingStudio.unity` 是單看模型的美術試景，不是遊戲入口。

### 操作

| 按鍵 | 作用 |
|---|---|
| WASD | 走路（畫面的上下左右） |
| Shift | 奔跑 |
| F | 集齊三顆後按一次拆下小球，等落地再按一次拆開剩餘兩顆 |
| 1 / 2 / 3 | 換操控哪一顆球（1 大、2 中、3 小） |
| E | 互動：疊回去、蓋章、吸火、點火（會吐出火球）、撿東西、聽歌 |
| Q | 把散開的球全部叫回來 |
| 滾輪 | 鏡頭拉遠拉近 |
| R | 重來 |
| F5 | 測試用：工坊裡按＝直接跳到赤土高原 |
| F9 | 測試用（只在 Editor）：工坊裡切換第三人稱背後跟隨鏡頭，Esc 放開滑鼠。[說明](../docs/design/WORKSHOP_THIRD_PERSON_TRIAL.md) |
| F6／F7／F8 | 全遊戲描邊切換，以下用陶匠工坊示範　[原版](../docs/images/pet-prototype/workshop-ink-0.png)／[淡描邊（預設）](../docs/images/pet-prototype/workshop-ink-1.png)／[較深描邊](../docs/images/pet-prototype/workshop-ink-2.png) |

## 遊戲流程（目前做到哪裡）

| 段落 | 內容 | 狀態 |
|---|---|---|
| 序章：陶匠工坊 | 三顆陶土球在廢棄的工坊醒來，窯、風箱、地窖，認識毛球 | ✅ 可玩，美術是目前最完整的 |
| 山洞通道 | 從工坊東邊的缺口走進山洞，一段鏡頭轉到側面的矮管道 | ✅ 可玩 |
| 赤土高原 | 第 1 區。紅土、金合歡、猴麵包樹、白蟻丘、長影族（長耳朵的高大牧人）的小村 | ✅ 可走，美術進行中 |
| 傳火 | 天慢慢變黑；在燒著的火堆吸火，按 E 吐火球點亮熄掉的燈（自己會暗一點） | ✅ |
| 壁畫谷（拿回紅色） | 褪色的壁畫：球滾過顏料坑沾色、疊起來混色、在壁畫的圈圈蓋章；解完歌者給一顆灰色的珠子 | ✅ 可玩 |
| 失色河 | 跳石過河、撿木造筏、逆流避岩、登崖點火、滑翔返航 | ✅ 灰盒等級 |
| 黃色那一段、主線故事 | 還沒做 | ❓ |

設計細節都在 **`docs/design/REGION_01_RED_EARTH_PLATEAU_V0_1.md`**（第 5 節玩法、第 6 節地圖、第 13 節第一章流程）。

## 截圖

| | |
|---|---|
| ![工坊](../docs/images/pet-prototype/01_workshop.png) 序章：陶匠工坊 | ![火球](../docs/images/pet-prototype/02_fireball.png) 吐火球點燈 |
| ![壁畫谷](../docs/images/pet-prototype/valley-playable.png) 壁畫谷。壁畫朝向鏡頭，左紅、下黃、右藍，右側有洗色水窪 | ![河道](../docs/images/pet-prototype/04_river_restored.png) 乾河道修好以後 |
| ![砂岩](../docs/images/pet-prototype/05_sandstone_in_game.png) Blender 做的紅砂岩放進遊戲 | ![砂岩模型](../docs/images/pet-prototype/06_sandstone_blender.png) 紅砂岩模型本身 |

## 檔案在哪裡

所有程式都在 `Assets/Scripts/`，全部用程式碼蓋場景（沒有手擺的 prefab）。

| 檔案 | 做什麼 |
|---|---|
| `PetGame.cs` | 進入點，決定現在在哪一區、輸入 |
| `PetGame.*.cs` | 各區、各系統的遊戲邏輯（`Ruins` 工坊、`Tunnel` 山洞、`RedEarth` 高原、`Fire` 傳火、`Mural` 壁畫、`River` 乾河道、`Hud` 介面） |
| `PetTrio.cs` | 三顆陶土球：疊、拆、顏色、火、自己發光 |
| `PetCompanion.cs` | 寵物毛球 |
| `PetRuins.cs` | 工坊的場景 |
| `PetTunnel.cs` | 山洞通道的場景 |
| `PetRedEarth.cs` | 赤土高原的地形、植物、村子、山脊、岩石擺放 |
| `PetMural.cs` | 壁畫謎題的場景和規則 |
| `PetRiver.cs` | 乾河道異域的場景 |
| `PetFire.cs` | 火堆、火把、烽火、火盆、火球 |
| `PetGreybox.cs` | 赤土高原整區灰盒（只看大小、距離用） |
| `PetCozy.cs` | 載入 Blender 做的模型 |
| `PetLook.cs` | 光、霧、後製 |
| `PetGlade.cs`、`PetMap.cs`、`PetRoom.cs`、`PetEnemy.cs`… | 更早期的實驗（戰鬥、提燈、小森林），目前沒在用 |

## 美術怎麼做的

- **卡通 shader**：`Assets/Resources/Cozy/CozyToon.shader`。顏色都畫在模型的頂點色上，不用貼圖。
- **Blender 做的模型**：`Assets/Resources/Cozy/*.fbx`（主角、毛球、長影族、樹、燈籠、小屋、石頭、紅砂岩）。紅砂岩的產生腳本在 `tools/blender/red_earth/build_rocks.py`，改參數重跑就能出新模型。
- **程式拼出來的**：工坊的牆、窯、家具，高原的地形和大部分小東西，都是程式碼拼的方塊、圓柱、橢球。
- **外部素材**：`Assets/Resources/KayKit/`（KayKit，CC0 授權）。
- 赤土高原的山體正在從「程式拉高的地形」換成 Blender 模型。已換：壁畫谷山脊、南崖、西崖、岩柱、石頭堆。還沒換：北邊大山、裂谷高牆、河道溝壁。

## 玩法與美術交接（2026-12-14）

- 所有經過 `PetGame.Build` 的地圖都會掛上 `PetInk`，預設 F7 柔和描邊，換區沿用當前選擇。F6 關閉，F8 加深。戶外依距離減淡，讓遠處的草木不搶畫面。獨立的美術試景保留自己的切換方式。
- 新機制可先搭灰盒。將碰撞、互動位置、遊戲狀態放在穩定的物件上，外觀做成可替換的子物件或獨立網格。普通不透明模型會跟著共用描邊，透明特效、特殊變形和獨立鏡頭需另行確認。用 F6 比對時也能排查描邊的效能成本。
- 高原金合歡共用 `PetRedEarth.Acacia`，保留樹幹碰撞，替換樹冠時檢查西南鏡頭下的遮擋。新裝飾用自己的亂數種子，避免影響其他物件位置。
- 谷地的色坑、水窪、歌者與壁畫位置都在 `PetMural`。畫面、碰撞及蓋章共用 `WallYaw`、`ToWorld` 和 `SlotStand`。`ValleyArt` 產生岩層與步石，背岩有獨立碰撞，調整時檢查北入口與繞行空間。河道復色由原來的玩法控制。
- 整區灰盒仍供測距與走線。新增模型換成正式外觀後，檢查窯火、夜色與日照下的輪廓，並測試互動提示、角色通行及鏡頭遮擋。

## 做這個專案的規則（使用者定的）

- **先玩法、後世界觀**；先做到能玩，再談美術。
- **鏡頭**：不要大幅度、常常切換的鏡頭（會暈）。
- **失序＝灰色**；異域＝一整塊區域的失序。
- **不放民間宗教的東西**（神桌、香爐、財神、石堆祭壇），暗房間裡也不放嚇人的人偶。
- **世界要多樣**：不是所有東西都是陶土，有不同種族。
- 介面文字、設計文件都用**繁體中文**。

## 已知問題

- 赤土高原的岩石頂面是一大片平的顏色，從高處看有點空。
- 北邊大山、裂谷牆還是舊的軟軟地形，跟新的砂岩模型對比明顯。
- 壁畫謎題已用傳送定位自動測過染色、洗色、拆球、混橙色、四處蓋章與歌者交付。完整步行動線仍待試玩。
- 長影族的歌者模型是借守群者縮小的，還沒有自己的模型。
