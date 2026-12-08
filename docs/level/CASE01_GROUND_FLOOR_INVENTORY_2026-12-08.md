# Case01〈第十七號門〉一樓現況盤點（Phase 0）與 Phase 1 共用互動底座
> 2026-12-08｜依 `CASE01_GROUND_FLOOR_IMPLEMENTATION_ROADMAP_2026-12-07.md` §0、§1 執行。盤點資料由 Unity 實際建出正式房子（`LanternPrototypeQA.Setup` → `LanternGraybox.BuildHouseV2`）後逐物件列出，**不是**由資產清單推定。座標為世界座標（m），房子原點 V2Origin (130, 0, 0)、倍率 1.3、家具倍率 1.1。

## 1. 房間範圍（實測）
| 房間 | 中心 | 尺寸 (x×y×z) |
|---|---|---|
| 店面（改衣店） | (134.23, 1.55, 3.25) | 8.45 × 3.70 × 6.50 |
| 起居餐廳 | (133.02, 1.62, 9.72) | 5.79 × 3.25 × 6.32 |
| 廚房 | (132.60, 1.75, 16.25) | 4.95 × 3.50 × 6.25 |
| 走廊／樓梯 | x 136.0～138.3、z 6.5～13.0 | 走廊淨寬約 1.2 m |
| 側院 | 主屋東側、z 13～19.5 | — |

## 2. 逐區現況（實際存在／文件規劃／待新增）

### 2.1 起居餐廳
- **實際存在（模型）**：單人扶手椅 `DN_Armchair`、書櫃 `DN_Bookcase`、餐桌 `DN_Table`＋桌上擺設、四張餐椅（一張拉開）、餐邊櫃 `DN_Sideboard`（模型內有兩扇下門 `Door.002/003`、兩扇玻璃門的獨立子網格）、邊桌、落地植物、地毯、拖鞋、壁龕（相簿 `DN_AlcoveAlbum`、碗、盒、罐、盤、茶壺、托盤、小門）、壁爐與爐台相框／鏡子、牆上全家福、門框身高刻痕、暖氣片、壁燈、吊燈、門簾、月曆 `V2DiningCalendar`（文字「十月 19 星期日」）、掛鐘、牆上照片、桌上一頓飯 `V2DiningSetting`、電扇、電視櫃 `V2TVCabinet`（模型內有左右櫃門子網格 `CabDoorL/R`）、電燈開關。
- **已有互動**：只有「餐廳的門」（`LanternToggle` ＋推門拉鋸 `LanternStruggle`）。其餘全部是裝飾。
- **文件規劃但不存在**：**沙發不存在**（只有一張單人扶手椅）→ 路線圖「客廳沙發坐下」事件需要新增沙發模型或改用扶手椅，待使用者決定。相簿只是壁龕上的裝飾模型，不能翻。月曆不能檢視。
- **可直接接互動的現成子網格**：餐邊櫃下門、電視櫃門（但門後是實心，打開會露出平面，需要補內部空間才能做開門）。

### 2.2 廚房
- **實際存在（模型）**：冰箱 `V2FridgeModel`（`v2_fridge`，**整台一塊網格，門沒有分開**，只有一條門縫線）、乾貨高櫃 `V2TallCupboard`（`v2_tall_cupboard`，有上下門子網格 `DoorHigh/DoorLow`，沒有碰撞；碰撞用的是隱藏的 `V2TallCabinet` 方塊）、餅乾鐵盒 `V2CookieTin`（`v2_cookie_tin`，**一整塊，蓋子沒有分開**）、水槽櫃 `V2SinkUnit`（兩扇櫃門子網格）、流理台雜物、炒鍋、微波爐、抽油煙機、米袋、垃圾桶、湯勺、碗筷、掛桿、木板封住的窗。A 方案的流理台、爐子、吊櫃、小桌、塑膠凳在正式布局（B）裡是隱藏的。
- **已有互動（盤點前）**：只有「廚房的門」，加上青春期進廚房時顯現的廚房↔側院通路（`LanternKitchenYardPassage`）。
- **盤點發現的問題**：鐵盒原本底部在 2.0 m，陷在高櫃模型頂端（2.19 m）裡，從地上看不到 → 本輪已改為坐在高櫃頂前緣（只擺正道具，不動高櫃與格局）。
- **文件規劃但不存在**：保鮮盒、杯子、信封與鑰匙、鍋蓋（炒鍋沒有蓋子）、冰箱內部。

### 2.3 走廊與轉折樓梯
- **實際存在**：直跑樓梯 `V2Step`×17（x 137.77、寬 1.11 m、踏面 0.30 m、級高約 0.205 m，z 7.56→12.33），行走用斜坡碰撞 `V2StairRamp`，頂端平台 `V2Landing`（y 3.47、2.47 × 0.52 m，往 -x 轉折），樓梯側牆與扶手、樓梯旁四張相框、電話與答錄機、鑰匙架、鏡子、月曆、走道地毯。樓梯下有一扇**裝飾用**小門 `V2UnderStairDoor`（0.70 × 1.70 m，沒有碰撞、不能開）與兩片封板（有碰撞）。
- **已有互動**：店面→走廊的門、餐廳的門（推門拉鋸）、通往側院的後門。
- **不存在**：樓梯缺口、梯段接口、錨定裝置；目前樓梯是連續可走的斜坡。

### 2.4 側院與通道
- **實際存在**：腳踏車、洗衣籃、晾衣繩與衣服、盆栽、紙箱、通往市場記憶空間的後門 `V2YardBackDoor`（`LanternUsable`）、紅線捲 `V2ThreadSpool`（`LanternUsable`）、門邊灰塵。
- 走廊↔側院（後門）與廚房↔側院（青春期顯現的通路）兩條路線都在。

### 2.5 地下室
- **完全不存在**（沒有入口、房間、梯段、儲物架）。
- **空間量測與風險**：唯一自然的入口候選是樓梯下的小門（0.70 × 1.70 m）。成人身高 1.80 m 過不去；走廊淨寬約 1.2 m，搬長梯段（HA-002）要轉 90° 進 0.7 m 的門會卡住。Phase 3 灰盒前要決定：把樓梯下的門加寬加高到至少 0.9 × 2.0 m（只動門，不動格局），或改用別的入口位置。

## 3. 可重用的既有系統
| 系統 | 檔案 | 用途 |
|---|---|---|
| 開關（Rotate／Slide／燈） | `Scripts/Lantern/LanternProps.cs` `LanternToggle` | 冰箱門、櫃門、抽屜、盒蓋、鍋蓋 |
| 近看（文件翻頁、照片翻面、物件旋轉） | `LanternProps.cs` `LanternInspectable`＋`LanternPrototypeQA.BeginInspect/StepInspect` | 相簿、信封、照片、保鮮盒日期 |
| 一般使用 | `LanternProps.cs` `LanternUsable` | 一次性動作、QA 按鈕 |
| 牽引（提燈光束抓東西） | `LanternProps.cs` `LanternTetherable`、`LanternActions.Grab` | 地下室箱子、梯段 |
| 搬大件（雙手） | `LanternShopInteract.cs` `LanternMovable`、`LanternCarry.cs` | 凳子、箱子墊腳；梯段搬運可參考 |
| 放置點 | `LanternPlacementSpot` | 梯段吸附位置可參考 |
| 推門拉鋸 | `LanternStruggle` | 已用在餐廳門 |
| 提燈放下／拿回 | `LanternV2Puzzles.PlaceLanternAt`、`LanternRig.PlacedAt` | 需要雙手時先放燈 |
| 提燈揭露 | `LanternReveal`（Dual／RealOnly 材質） | 照射才顯現的痕跡 |
| 記憶年齡、眼高、身體、手搆得到的高度 | `LanternPrototypeQA` `MemoryAge`、`ReachAboveEye`、`LanternActions.ReachTop` | 三年齡可及性 |
| 影子殘影字幕 | `LanternEcho`＋`LanternPrototypeQA` 的 `subtitleText/subtitleBand` | **有黑底，不符合 §16.4**；待新字幕試過後再換 |

## 4. 與 §16 衝突、本輪刻意不改的地方
- `LanternPrototypeQA.UpdateMemoryAge` 仍是舊規則：第一次進餐廳（或廚房）就變青春期、青春期從廚房走進側院就變成年。§16 要求「普通進出房間不得直接觸發年齡變化」，但客廳青春期事件與廚房成年事件的演出待定，所以本輪不改，**Phase 2 以事件觸發取代**。
- 影子殘影字幕的黑底：§16.4 新字幕先在獨立 QA 給使用者試，通過後再換。

## 5. 已存在／需修改／需新增
| 項目 | 狀態 | 檔案／模型 |
|---|---|---|
| 開關元件（冰箱門、抽屜、盒蓋、鍋蓋） | 已存在，本輪擴充（容器、高度、事件 ID） | `Scripts/Lantern/LanternProps.cs` |
| 近看 | 已存在，本輪接上事件紀錄 | `Scripts/Lantern/LanternPrototypeQA.cs` |
| 拿起／放下／放回原處 | **本輪新增** `LanternPickup` | `Scripts/Lantern/LanternHomeInteract.cs`、`LanternActions.cs` |
| 事件狀態（開過、拿過、放回、看過、一次性記憶事件；長大不清） | **本輪新增** `LanternEventState` | `LanternHomeInteract.cs` |
| 純文字字幕（§16.4） | **本輪新增** `LanternSubtitles`（只在 QA 場景說話） | `LanternHomeInteract.cs`、`LanternPrototypeQA.cs` |
| 一樓互動 QA 場景 | **本輪新增** | `Editor/LanternHomeInteractQABuilder.cs`、`Scripts/Lantern/LanternHomeQA.cs`、`Scenes/Case01HomeInteractQA.unity` |
| 正式廚房餅乾鐵盒：拿下來、看、放下、放回 | **本輪新增**（蓋子待模型） | `LanternHomeInteract.cs` `MakeCookieTinPickup`、`LanternHouseV2.cs` |
| 冰箱開門 | 需修改模型 | `v2_fridge` 要拆出門與內部（層板、保鮮盒） |
| 鐵盒開蓋 | 需修改模型 | `v2_cookie_tin` 要拆出蓋子 |
| 高櫃開門、餐邊櫃抽屜／門、電視櫃門 | 需修改模型 | 門後要有內部空間 |
| 沙發 | 需新增或改用扶手椅（待決定） | — |
| 可翻的相簿、保鮮盒、杯子、信封與鑰匙、鍋蓋 | 需新增模型 | — |
| 年齡改由事件觸發 | 需修改（Phase 2） | `LanternPrototypeQA.UpdateMemoryAge` |
| 地下室入口、房間、梯段、儲物架 | 需新增（Phase 3，先量測／灰盒） | — |
| 樓梯缺口、接口、錨定裝置 | 需新增（Phase 3） | `V2StairsAndUpper` |
| 幼年墊高拿鐵盒（廚房凳子） | 需新增（Phase 2） | 可沿用 `LanternMovable` |

## 6. Phase 1 共用互動規格（已實作）
- **開關**：`LanternToggle`。`Inside`＝裝在哪個容器裡（容器關著時瞄不到、拿不到）；`ReachY`＝手要伸到的高度；`EventId`＝開關時記 `opened:`／`closed:`。不做判定條、不做手部動畫，只有物件本身旋轉或滑動。
- **瞄準**：撞到的那個物件往上找，最近的那一層先算（抽屜裡的信封會先選到信封，不是抽屜）。
- **拿起／放下／放回**：`LanternPickup`。E 拿起 → 右手舉起來握著（收起穩定器；小東西握在拳裡、大一點的托在手上，太大的縮到手掌大小）→ 對著平的地方 E 放下（放不下會說「這裡放不下」）→ 對著原處 E 放回（容器要開著、手要搆得到）。不用物理，不會滾走或卡進牆裡；傳送、重新開始時自動回到原處。可設 `InspectOnPickup`，拿起時順便近看（保鮮盒看日期）。拿著小東西時不能搬大件、不能牽引。
- **近看**：沿用既有近看。近看時放開滑鼠游標、視角不動；按住左鍵拖曳旋轉物件，點一下左鍵（沒拖）或 A／D 翻頁翻面，E 或 Esc 放下；近看時不能走。看完記 `inspected:`。
- **事件狀態**：`World.Events`。`Mark`／`Has`／`Count`／`Once`（一次性）。長大不清，只有 `StartV2`、`ResetScene` 才清。
- **年齡可及性**：手搆得到的高度＝站立眼高＋0.22×身高＋0.2 m（幼年約 1.26 m、青春期約 1.59 m、成年約 2.22 m），跟既有的電箱、外套規則一致。
- **字幕**：`LanternSubtitles.Say(說話者, 台詞)`，格式「說話者：台詞」（沒有說話者時只有台詞）；畫面下方中央、白色純文字、沒有框底陰影描邊；淡入 0.3 秒、淡出 0.45 秒；停留時間依字數 2.2～7 秒；排隊依序播；不暫停探索；E 提示在準心下方，位置分開。

## 7. QA 場景與測試步驟
- 入口：Unity 選單 **Shepherd → 一樓互動 QA（測試道具＋字幕）**（每次會重建場景 `Assets/Exploration/Scenes/Case01HomeInteractQA.unity` 並進入 Play）。正式遊戲仍是「Shepherd → 提燈原型（正式遊戲）」。
- 房間右上角顯示：年齡、眼高、手搆得到的高度、手上拿的東西、事件紀錄。
- 步驟：
  1. 冰箱（左後）：E 開門 → 對保鮮盒 E 拿起（會拿到眼前，A／D 翻頁）→ E 結束近看 → 對著原處 E 放回 → E 關門。門關著時保鮮盒應該拿不到。
  2. 矮櫃：E 拉開抽屜 → 對信封 E 近看、翻頁 → Esc 也能退出。
  3. 桌子：E 掀開鐵盒蓋 → 對照片 E 近看（按住左鍵拖曳旋轉、點一下翻面）；E 掀起鍋蓋；E 拿起杯子（看右手有沒有握著）→ 對桌上空處 E 放下 → 再拿起 → 放回原處。
  4. 高櫃（右後）：用牆上「切換年齡」按鈕在幼年／青春期／成年之間切換，只有成年拿得到櫃頂盒子；切換年齡後，之前開過的門與事件紀錄都還在。
  5. 牆上按鈕：字幕單句、連續三句、長句、清除；字幕播放時照樣可以走動、互動。「一次性記憶事件」只會觸發一次。「房間燈光亮／暗」切到只剩提燈，看暗處的字幕可讀性（§16.4 要求明暗都看；複雜紋理與室外場景要等接進正式場景前再測）。
- 正式場景：成年在廚房高櫃前，看向櫃頂的餅乾鐵盒，E 拿下來（拿到眼前轉著看）→ E 結束近看 → 放到流理台／地上，或對著櫃頂放回。幼年／青春期拿不到（墊腳之後再接）。
